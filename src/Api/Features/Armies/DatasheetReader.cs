using System.Globalization;
using System.Text.RegularExpressions;

namespace Api.Features.Armies;

/// <summary>Reads the text files that <c>extractor/</c> makes from the owner's datasheets. They never enter the repo.</summary>
public static partial class DatasheetReader
{
    /// <summary>Abilities that change nothing in the lessons, or only within half range, which the lessons avoid.</summary>
    private static readonly string[] Harmless =
        ["ASSAULT", "CLOSE-QUARTERS", "HEAVY", "IGNORES COVER", "MELTA", "ONE SHOT", "PRECISION", "PSYCHIC"];

    /// <summary>Returns null when the numbers cannot be read: no guessing.</summary>
    public static Unit? Read(string text)
    {
        Dictionary<string, string> sections = new(StringComparer.OrdinalIgnoreCase);
        foreach (var section in text.Split("\n## "))
            sections.TryAdd(section.Split('\n')[0].Trim(), section);

        var name = NameLine().Match(text);
        var stats = StatLine().Match(text);
        if (!name.Success || !stats.Success) return null;

        if (!TryNumber(stats.Groups["m"].Value, out var move)
            || !TryNumber(stats.Groups["t"].Value, out var toughness)
            || !TryNumber(stats.Groups["sv"].Value, out var save)
            || !TryNumber(stats.Groups["w"].Value, out var wounds)
            || !TryNumber(stats.Groups["ld"].Value, out var leadership)
            || !TryNumber(stats.Groups["oc"].Value, out var control))
            return null;

        var invulnerable = Section("INVULNERABLE SAVE") is { Length: > 0 } invulnText
            && Digits().Match(invulnText) is { Success: true } found
            && TryNumber(found.Value, out var invuln)
            ? invuln
            : (int?)null;

        var weapons = WeaponLine().Matches(text).Select(ReadWeapon).ToArray();
        return new Unit(
            CultureInfo.InvariantCulture.TextInfo.ToTitleCase(name.Groups[1].Value.Trim().ToLowerInvariant()).Replace(" In ", " in "),
            Models: 1,
            new Stats(move, toughness, save, wounds, leadership, control, invulnerable))
        {
            Weapons = weapons,
            Sheet = new Sheet(weapons)
            {
                Core = [.. Section("CORE ABILITIES").Split([',', '\n'], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)],
                Abilities = [.. ReadAbilities(Section("ABILITIES")).Concat(ReadAbilities(Section("PSYCHIC ABILITIES")))],
                Swaps = ReadSwaps(Section("WARGEAR OPTIONS")),
            },
            Keywords = [.. $"{Section("KEYWORDS")};{Section("CORE ABILITIES")}".Split([';', ',', '\n']).Select(k => k.Trim().ToUpperInvariant()).Where(k => k.Length > 0)],
        };

        string Section(string title) => sections.TryGetValue(title, out var body) ? string.Join('\n', body.Split('\n').Skip(1)) : "";
    }

    private static Weapon ReadWeapon(Match line)
    {
        string Text(string key) => line.Groups[key].Value;
        var abilities = $"{Text("hunter")},{Text("abilities")}".Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        var unknown = abilities.FirstOrDefault(a => !IsKnown(a));
        var torrent = abilities.Contains("TORRENT");
        var lethal = abilities.Contains("LETHAL HITS");
        var devastating = abilities.Contains("DEVASTATING WOUNDS");
        var skill = Digits().Match(Text("skill"));

        string? later = unknown is not null ? T($"It uses [{unknown}], which has no lesson yet.", $"Usa [{unknown}], que todavía no tiene lección.")
            : lethal && devastating ? T("With Lethal Hits and Devastating Wounds, you must choose. That choice has no lesson yet.", "Con Lethal Hits y Devastating Wounds, tienes que elegir. Esa elección todavía no tiene lección.")
            : !int.TryParse(Text("a"), out _) && RolledNumber.Parse(Text("a")) is null ? T("Its number of attacks could not be read. Check the datasheet file.", "No se pudo leer su número de ataques. Revisa el archivo de la hoja de datos.")
            : !int.TryParse(Text("d"), out _) && RolledNumber.Parse(Text("d")) is null ? T("Its damage could not be read. Check the datasheet file.", "No se pudo leer su daño. Revisa el archivo de la hoja de datos.")
            : !torrent && !skill.Success ? T("Its skill could not be read. Check the datasheet file.", "No se pudo leer su habilidad. Revisa el archivo de la hoja de datos.")
            : null;

        var rawAp = Number(Text("ap"));
        var ap = rawAp == int.MinValue ? 0 : Math.Abs(rawAp);

        return new Weapon(
            Text("name").Trim(), Number(Text("range")), Number(Text("a")), skill.Success ? Number(skill.Value) : 0,
            Number(Text("s")), ap, Number(Text("d")))
        {
            Torrent = torrent,
            TwinLinked = abilities.Contains("TWIN-LINKED"),
            Lethal = lethal,
            Devastating = devastating,
            Blast = Level("BLAST"),
            SustainedHits = Level("SUSTAINED HITS"),
            RapidFire = Level("RAPID FIRE"),
            RolledAttacks = int.TryParse(Text("a"), out _) ? null : Text("a"),
            RolledDamage = int.TryParse(Text("d"), out _) ? null : Text("d"),
            Abilities = abilities,
            Later = later,
        };

        // "BLAST 2" is 2, a bare "BLAST" is 1, no BLAST is 0.
        int Level(string ability) =>
            abilities.FirstOrDefault(a => Base(a) == ability) is not { } found ? 0
            : Digits().Match(found) is { Success: true } level ? Number(level.Value)
            : 1;
    }

    private static IReadOnlyList<SheetAbility> ReadAbilities(string text)
    {
        List<SheetAbility> abilities = [];
        string? name = null;
        var body = "";
        foreach (var raw in text.Split('\n'))
        {
            var line = raw.Trim();
            if (line.Length == 0) continue;
            var start = AbilityLine().Match(line);
            if (start.Success && start.Groups["name"].Value.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length <= 8)
            {
                if (name is not null) abilities.Add(new(name, body));
                name = start.Groups["name"].Value;
                body = start.Groups["text"].Value;
            }
            else if (name is not null)
                body += (line.StartsWith('•') ? "\n" : " ") + line;
        }
        if (name is not null) abilities.Add(new(name, body));
        return abilities;
    }

    private static IReadOnlyList<string> ReadSwaps(string text)
    {
        List<string> swaps = [];
        foreach (var raw in text.Split('\n'))
        {
            var line = raw.Trim();
            if (line.StartsWith('•')) swaps.Add(line[1..].Trim());
            else if (swaps.Count > 0 && line.StartsWith('-')) swaps[^1] += "\n" + line;
            else if (swaps.Count > 0 && line.Length > 0) swaps[^1] += " " + line;
        }
        return swaps;
    }

    private static bool IsKnown(string ability) =>
        Base(ability) is var name && (Harmless.Contains(name) || name is "TORRENT" or "TWIN-LINKED" or "BLAST" or "SUSTAINED HITS" or "RAPID FIRE" or "LETHAL HITS" or "DEVASTATING WOUNDS");

    private static string Base(string ability) => ability.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9', ' ');

    private static bool TryNumber(string text, out int number) => int.TryParse(text, CultureInfo.InvariantCulture, out number);

    /// <summary>Zero for anything that is not a plain number, such as Melee or D6.</summary>
    private static int Number(string text) => TryNumber(text, out var number) ? number : 0;

    [GeneratedRegex(@"^DATASHEET: (.+)$", RegexOptions.Multiline)]
    private static partial Regex NameLine();

    [GeneratedRegex(@"^M (?<m>\d+)"" \| T (?<t>\d+) \| SV (?<sv>\d)\+ \| W (?<w>\d+) \| LD (?<ld>\d+)\+ \| OC (?<oc>\d+)", RegexOptions.Multiline)]
    private static partial Regex StatLine();

    [GeneratedRegex(@"^- (?:(?<hunter>HUNTER: \S+) )?(?<name>.+?)(?: \[(?<abilities>[^\]]*)\])?: Range (?<range>\d+|Melee)""? \| A (?<a>\S+) \| [BW]S (?<skill>\S+) \| S (?<s>\d+) \| AP (?<ap>-?\d+) \| D (?<d>\S+)\s*$", RegexOptions.Multiline)]
    private static partial Regex WeaponLine();

    [GeneratedRegex(@"\d+")]
    private static partial Regex Digits();

    [GeneratedRegex(@"^(?<name>[A-Z][^:]*):\s*(?<text>.*)$")]
    private static partial Regex AbilityLine();
}
