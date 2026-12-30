using Api.Common;
using Api.Data;
using Api.Features.Training;
using Microsoft.EntityFrameworkCore;

namespace Api.Features.Armies;

/// <summary>The army the whole app plays with: the pasted list, else the one in the rules folder, else the practice army.</summary>
public sealed class ArmySource(ArmyFolder folder, AppDbContext db, ITrainingRepository training)
{
    public static Error NoList => new(ErrorKind.Invalid, "list",
        T("We found no units in this text. Copy the whole export of the official app.", "No encontramos unidades en este texto. Copia toda la exportación de la app oficial."));

    public async Task<Army> LoadAsync(CancellationToken ct) => folder.Load(await PastedAsync(ct));

    /// <summary>The army of the lessons, or, when the unit is not in it, every unit of the list we have a datasheet for.</summary>
    public async Task<Army> LoadWithAsync(string unit, CancellationToken ct)
    {
        var pasted = await PastedAsync(ct);
        var army = folder.Load(pasted);
        return army.Find(unit) is null ? folder.LoadKnown(pasted) : army;
    }

    public async Task<GetArmyList.Response> DescribeAsync(CancellationToken ct)
    {
        var pasted = await PastedAsync(ct);
        var files = folder.DescribeFiles(pasted is not null);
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

        return new GetArmyList.Response(list.Name, pasted is null ? GetArmyList.ListSource.File : GetArmyList.ListSource.Saved, folder.Load(pasted).IsYours)
        {
            Points = list.Points,
            Limit = list.Limit,
            Detachments = list.Detachments,
            Units = [.. list.Units.Select(u => new GetArmyList.ListUnit(u.Name, u.Points,
                files.Sheets.FirstOrDefault(s => s.Name.Equals(u.Name, StringComparison.OrdinalIgnoreCase))?.Id))],
        };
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
