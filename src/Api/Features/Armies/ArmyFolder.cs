namespace Api.Features.Armies;

/// <summary>
/// The player's army, read from the rules folder on this computer: <c>*/army-lists/*.txt</c> and the
/// <c>datasheets</c> beside it. Read again every time, so a corrected file counts at once.
/// </summary>
public sealed class ArmyFolder(IConfiguration configuration)
{
    private static readonly string Default =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads", "40k-core-rules-text");

    public Army Load()
    {
        var folder = configuration["Army:Folder"] ?? Default;
        if (!Directory.Exists(folder)) return PracticeArmy.Army;

        var list = Directory.EnumerateDirectories(folder)
            .Select(faction => Path.Combine(faction, "army-lists"))
            .Where(Directory.Exists)
            .SelectMany(lists => Directory.EnumerateFiles(lists, "*.txt"))
            .Order()
            .FirstOrDefault();
        if (list is null) return PracticeArmy.Army;

        var datasheets = Path.Combine(Path.GetDirectoryName(list)!, "..", "datasheets");
        if (!Directory.Exists(datasheets)) return PracticeArmy.Army;

        var sheets = Directory.EnumerateFiles(datasheets, "*.txt").Select(f => DatasheetReader.Read(File.ReadAllText(f))).OfType<Unit>().ToList();
        var army = ArmyListReader.Read(File.ReadAllText(list), sheets);

        // The lessons need somebody to shoot, somebody to fight and two different units.
        var usable = army.Units.Count > 1
            && army.Units.Any(u => u.Ready(melee: false).Any())
            && army.Units.Any(u => u.Ready(melee: true).Any());
        if (!usable) return PracticeArmy.Army;

        var notes = Path.Combine(datasheets, "..", "army-notes.json");
        return File.Exists(notes) ? army with { Notes = ArmyNotes.Read(File.ReadAllText(notes)) } : army;
    }
}
