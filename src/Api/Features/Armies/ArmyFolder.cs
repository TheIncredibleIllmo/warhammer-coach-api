using Api.Common;

namespace Api.Features.Armies;

/// <summary>
/// The player's army, read from the rules folder on this computer: <c>*/army-lists/*.txt</c> and the
/// <c>datasheets</c> beside it. Read again every time, so a corrected file counts at once.
/// </summary>
public sealed partial class ArmyFolder(IConfiguration configuration, ILogger<ArmyFolder> log)
{
    private static readonly string Default =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads", "40k-core-rules-text");

    internal static string Folder(IConfiguration configuration) => configuration["Army:Folder"] ?? Default;

    /// <summary>Always an army: without files, or when they cannot be read, it is the practice army.</summary>
    /// <param name="pasted">The list the player saved in the app. It goes before the one in the folder.</param>
    public Army Load(string? pasted = null)
    {
        var army = LoadKnown(pasted);

        // The lessons need somebody to shoot, somebody to fight and two different units.
        var usable = army.Units.Count > 1
            && army.Units.Any(u => u.Ready(melee: false).Any())
            && army.Units.Any(u => u.Ready(melee: true).Any());
        return usable ? army : PracticeArmy.Army;
    }

    /// <summary>Every unit we have a datasheet for, also when they are too few for the lessons.</summary>
    public Army LoadKnown(string? pasted)
    {
        if (Read(pasted).Get(out var army, out var error)) return army;

        Unreadable(log, error.Code);
        return PracticeArmy.Army;
    }

    private Result<Army> Read(string? pasted)
    {
        try
        {
            return Find(pasted);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return new Error(ErrorKind.Unreadable, "army-files", e.Message);
        }
    }

    private sealed record Files(string? Text, IReadOnlyList<(Unit Unit, string Folder)> Sheets);

    internal (string? Text, IReadOnlyList<Unit> Sheets) DescribeFiles(bool all)
    {
        try
        {
            var files = ReadFiles(all);
            return (files.Text, [.. files.Sheets.Select(s => s.Unit)]);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Unreadable(log, "army-files");
            return (null, []);
        }
    }

    private Files ReadFiles(bool all)
    {
        var folder = Folder(configuration);
        if (!Directory.Exists(folder)) return new(null, []);

        var factions = Directory.EnumerateDirectories(folder).Order(StringComparer.Ordinal).ToList();
        var list = factions
            .Select(faction => Path.Combine(faction, "army-lists"))
            .Where(Directory.Exists)
            .SelectMany(lists => Directory.EnumerateFiles(lists, "*.txt"))
            .Order(StringComparer.Ordinal)
            .FirstOrDefault();
        var listFolder = list is null ? null : Directory.GetParent(Path.GetDirectoryName(list)!)!.FullName;
        var sheetFolders = all ? factions : factions.Where(f => f == listFolder);
        var sheets = sheetFolders
            .Select(f => Path.Combine(f, "datasheets"))
            .Where(Directory.Exists)
            .SelectMany(d => Directory.EnumerateFiles(d, "*.txt"))
            .Order(StringComparer.Ordinal)
            .Select(f => (Unit: DatasheetReader.Read(File.ReadAllText(f)), Folder: Directory.GetParent(Path.GetDirectoryName(f)!)!.FullName))
            .Where(s => s.Unit is not null)
            .Select(s => (s.Unit!, s.Folder))
            .ToList();
        return new(list is null ? null : File.ReadAllText(list), sheets);
    }

    private Army Find(string? pasted)
    {
        var files = ReadFiles(pasted is not null);
        var text = pasted ?? files.Text;
        if (text is null || (pasted is not null && ArmyListReader.ReadList(pasted) is null)) return PracticeArmy.Army;
        var army = ArmyListReader.Read(text, [.. files.Sheets.Select(s => s.Unit)]);
        if (army.Units.Count == 0) return PracticeArmy.Army;

        var folder = files.Sheets.First(s => army.Find(s.Unit.Id) is not null).Folder;
        var notes = ReadNotes(folder);
        if (pasted is not null)
        {
            var lists = Path.Combine(folder, "army-lists");
            var file = Directory.Exists(lists) ? Directory.EnumerateFiles(lists, "*.txt").Order(StringComparer.Ordinal).FirstOrDefault() : null;
            var original = file is null ? null : ArmyListReader.ReadList(File.ReadAllText(file));
            var supplied = ArmyListReader.ReadList(pasted);
            if (original is null || supplied is null || !string.Equals(original.Detachments, supplied.Detachments, StringComparison.OrdinalIgnoreCase))
                notes = notes with { Steps = [], Stratagems = [] };
        }
        return army with { Notes = notes };
    }

    /// <summary>In the player's language if there is such a file, otherwise in English. A broken file counts as no file.</summary>
    private ArmyNotes ReadNotes(string folder)
    {
        string[] names = IsSpanish ? ["army-notes.es.json", "army-notes.json"] : ["army-notes.json"];
        foreach (var file in names.Select(n => Path.Combine(folder, n)).Where(File.Exists))
        {
            if (ArmyNotes.Read(File.ReadAllText(file)).Get(out var notes, out var error)) return notes;
            Unreadable(log, error.Code);
        }

        return ArmyNotes.None;
    }

    // Names the problem, never what is in the file.
    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not read the player's files ({Problem}). Going on without them.")]
    private static partial void Unreadable(ILogger log, string problem);
}
