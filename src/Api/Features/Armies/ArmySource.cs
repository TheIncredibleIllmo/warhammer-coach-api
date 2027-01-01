using Api.Common;
using Api.Data;
using Api.Features.Opponents;
using Api.Features.Training;
using Microsoft.EntityFrameworkCore;

namespace Api.Features.Armies;

public sealed record ArmyFiles(ArmyFolder Folder, Library Library);

/// <summary>The army the whole app plays with: the pasted list, else the one in the library, else the practice army.</summary>
public sealed class ArmySource(ArmyFiles armyFiles, AppDbContext db, ITrainingRepository training)
{
    public static Error NoList => new(ErrorKind.Invalid, "list",
        T("We found no units in this text. Copy the whole export of the official app.", "No encontramos unidades en este texto. Copia toda la exportación de la app oficial."));

    public async Task<Army> LoadAsync(CancellationToken ct)
    {
        var pasted = await PastedAsync(ct);
        return armyFiles.Folder.Load(await armyFiles.Library.ReadAsync(ct), pasted);
    }

    /// <summary>The player's list for pages that only show something: also when it is too small for the lessons.</summary>
    public async Task<Army> LoadKnownAsync(CancellationToken ct)
    {
        var pasted = await PastedAsync(ct);
        return armyFiles.Folder.LoadKnown(await armyFiles.Library.ReadAsync(ct), pasted);
    }

    /// <summary>The army of the lessons, or, when the unit is not in it, every unit of the list we have a datasheet for.</summary>
    public async Task<Army> LoadWithAsync(string unit, CancellationToken ct)
    {
        var pasted = await PastedAsync(ct);
        var texts = await armyFiles.Library.ReadAsync(ct);
        var army = armyFiles.Folder.Load(texts, pasted);
        return army.Find(unit) is null ? armyFiles.Folder.LoadKnown(texts, pasted) : army;
    }

    /// <summary>The armies to play against. Always at least one.</summary>
    public async Task<IReadOnlyList<Opponent>> LoadOpponentsAsync(CancellationToken ct) =>
        OpponentFolder.Load(await armyFiles.Library.ReadAsync(ct));

    public async Task<GetArmyList.Response> DescribeAsync(CancellationToken ct)
    {
        var pasted = await PastedAsync(ct);
        var texts = await armyFiles.Library.ReadAsync(ct);
        var files = armyFiles.Folder.DescribeFiles(texts, pasted is not null);
        var text = pasted ?? files.Text;
        var list = text is null ? null : ArmyListReader.ReadList(text);
        if (list is null)
        {
            var practice = PracticeArmy.Army;
            return new GetArmyList.Response(practice.Name, GetArmyList.ListSource.Practice, true)
            {
                Units = [.. practice.Units.Select(u => new GetArmyList.ListUnit(u.Name, null, u.Id))],
            };
        }

        return new GetArmyList.Response(list.Name, pasted is null ? GetArmyList.ListSource.File : GetArmyList.ListSource.Saved, armyFiles.Folder.Load(texts, pasted).IsYours)
        {
            Points = list.Points,
            Limit = list.Limit,
            Detachments = list.Detachments,
            Units = [.. list.Units.Select(u => new GetArmyList.ListUnit(u.Name, u.Points,
                files.Sheets.FirstOrDefault(s => s.Name.Equals(u.Name, StringComparison.OrdinalIgnoreCase))?.Id))],
        };
    }

    /// <summary>Weapon swaps for the player's list, with what is still free in it.</summary>
    public async Task<GetSwaps.Response> SwapsAsync(CancellationToken ct)
    {
        var pasted = await PastedAsync(ct);
        var texts = await armyFiles.Library.ReadAsync(ct);
        var army = armyFiles.Folder.LoadKnown(texts, pasted);
        var text = pasted ?? armyFiles.Folder.DescribeFiles(texts, false).Text;
        var list = text is null ? null : ArmyListReader.ReadList(text);
        var prices = army.Faction is { } faction
            ? texts.In(faction).FirstOrDefault(f => f.Name.EndsWith("points.md", StringComparison.Ordinal))?.Body
            : null;
        return SwapAdvice.For(army, prices ?? "", list?.Limit - list?.Points);
    }

    public async Task<Result<GetArmyList.Response>> SaveAsync(string text, CancellationToken ct)
    {
        if (ArmyListReader.ReadList(text) is null) return NoList;
        var saved = await training.ChangePlayerAsync<Done>(async _ =>
        {
            var existing = await db.SavedLists.SingleOrDefaultAsync(l => l.PlayerId == Player.LocalId, ct);
            if (existing is null) db.SavedLists.Add(new SavedList { PlayerId = Player.LocalId, Text = text });
            else existing.Text = text;
            return new Done();
        }, ct);
        if (!saved.Get(out _, out var error)) return error;
        return await DescribeAsync(ct);
    }

    /// <summary>With the player locked, so it never meets a list that is being saved.</summary>
    public Task<Result<Done>> ForgetAsync(CancellationToken ct) =>
        training.ChangePlayerAsync<Done>(async _ =>
        {
            await db.SavedLists.Where(l => l.PlayerId == Player.LocalId).ExecuteDeleteAsync(ct);
            return new Done();
        }, ct);

    private Task<string?> PastedAsync(CancellationToken ct) =>
        db.SavedLists.AsNoTracking().Where(l => l.PlayerId == Player.LocalId).Select(l => l.Text).SingleOrDefaultAsync(ct);
}
