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
    public Army Load()
    {
        if (Read().Get(out var army, out var error)) return army;

        Unreadable(log, error.Code);
        return PracticeArmy.Army;
    }

    private Result<Army> Read()
    {
        try
        {
            return Find();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return new Error(ErrorKind.Unreadable, "army-files", e.Message);
        }
    }

    private Army Find()
    {
        var folder = Folder(configuration);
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

        return army with { Notes = ReadNotes(Path.Combine(datasheets, "..")) };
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
