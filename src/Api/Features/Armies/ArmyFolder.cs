using System.Text.RegularExpressions;
using Api.Common;

namespace Api.Features.Armies;

/// <summary>
/// The player's army, read from the library: <c>*/army-lists/*.txt</c> and the
/// <c>datasheets</c> beside it.
/// </summary>
public sealed partial class ArmyFolder(ILogger<ArmyFolder> log)
{
    /// <summary>Always an army: without usable texts, it is the practice army.</summary>
    /// <param name="texts">The texts in the library.</param>
    /// <param name="pasted">The list the player saved in the app. It goes before the one in the library.</param>
    public Army Load(LibraryTexts texts, string? pasted = null)
    {
        var army = LoadKnown(texts, pasted);

        // The lessons need somebody to shoot, somebody to fight and two different units.
        var usable = army.Units.Count > 1
            && army.Units.Any(u => u.Ready(melee: false).Any())
            && army.Units.Any(u => u.Ready(melee: true).Any());
        return usable ? army : PracticeArmy.Army;
    }

    /// <summary>Every unit we have a datasheet for, also when they are too few for the lessons.</summary>
    public Army LoadKnown(LibraryTexts texts, string? pasted) => Find(texts, pasted);

    private sealed record Files(string? Text, IReadOnlyList<(Unit Unit, string Faction)> Sheets);

    public (string? Text, IReadOnlyList<Unit> Sheets) DescribeFiles(LibraryTexts texts, bool all)
    {
        var files = ReadFiles(texts, all);
        return (files.Text, [.. files.Sheets.Select(s => s.Unit)]);
    }

    private static Files ReadFiles(LibraryTexts texts, bool all)
    {
        var factions = texts.All.Select(Faction).Where(f => f.Length > 0).Distinct(StringComparer.Ordinal).ToList();
        var list = factions
            .Select(faction => FirstList(texts, faction))
            .OfType<LibraryText>()
            .OrderBy(file => file.Name, StringComparer.Ordinal)
            .FirstOrDefault();
        var listFaction = list is null ? null : Faction(list);
        var sheetFactions = all ? factions : factions.Where(f => f == listFaction);
        var sheets = sheetFactions
            .SelectMany(f => texts.In($"{f}/datasheets"))
            .OrderBy(file => file.Name, StringComparer.Ordinal)
            .Select(file => (Unit: DatasheetReader.Read(file.Body), Faction: Faction(file)))
            .Where(s => s.Unit is not null)
            .Select(s => (s.Unit!, s.Faction))
            .ToList();
        return new(list?.Body, sheets);
    }

    private static string Faction(LibraryText file) => file.Folder.Split('/', 2)[0];

    private static LibraryText? FirstList(LibraryTexts texts, string faction) =>
        texts.In($"{faction}/army-lists").FirstOrDefault(file => Path.GetExtension(file.Name) == ".txt");

    private Army Find(LibraryTexts texts, string? pasted)
    {
        var files = ReadFiles(texts, pasted is not null);
        var text = pasted ?? files.Text;
        if (text is null) return PracticeArmy.Army;
        var supplied = ArmyListReader.ReadList(text);
        if (pasted is not null && supplied is null) return PracticeArmy.Army;
        var army = ArmyListReader.Read(text, [.. files.Sheets.Select(s => s.Unit)]);
        if (army.Units.Count == 0) return PracticeArmy.Army;

        var faction = files.Sheets.First(s => army.Find(s.Unit.Id) is not null).Faction;
        var notes = ReadNotes(texts, faction);
        if (pasted is not null)
        {
            var file = FirstList(texts, faction);
            var original = file is null ? null : ArmyListReader.ReadList(file.Body);
            if (original is null || supplied is null || !string.Equals(original.Detachments, supplied.Detachments, StringComparison.OrdinalIgnoreCase))
                notes = notes with { Steps = [], Stratagems = [] };
        }
        return army with
        {
            Notes = notes,
            Faction = faction,
            Disposition = supplied?.Disposition,
            Detachments = supplied?.Detachments is { } names
                ? [.. DetachmentSeparator().Split(names).Select(name => name.Trim()).Where(name => name.Length > 0)]
                : [],
        };
    }

    [GeneratedRegex(@" and |,", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DetachmentSeparator();

    /// <summary>In the player's language if there is such a file, otherwise in English. A broken file counts as no file.</summary>
    private ArmyNotes ReadNotes(LibraryTexts texts, string faction)
    {
        string[] names = IsSpanish ? ["army-notes.es.json", "army-notes.json"] : ["army-notes.json"];
        foreach (var name in names)
        {
            var text = texts.Find($"{faction}/{name}");
            if (text is null) continue;
            if (ArmyNotes.Read(text).Get(out var notes, out var error)) return notes;
            Unreadable(log, error.Code);
        }

        return ArmyNotes.None;
    }

    // Names the problem, never what is in the file.
    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not read the player's files ({Problem}). Going on without them.")]
    private static partial void Unreadable(ILogger log, string problem);
}
