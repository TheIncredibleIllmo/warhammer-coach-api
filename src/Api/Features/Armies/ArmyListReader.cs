using System.Globalization;
using System.Text.RegularExpressions;

namespace Api.Features.Armies;

/// <summary>Reads a list exported from the official app and keeps the units we have a datasheet for.</summary>
public static partial class ArmyListReader
{
    private sealed record Item(bool Nested, int Count, string Name);

    public static Army Read(string text, IReadOnlyList<Unit> sheets)
    {
        var name = ReadList(text)?.Name ?? T("My army", "Mi ejército");
        List<Unit> units = [];
        Unit? sheet = null;
        List<Item> items = [];

        foreach (var line in text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries).Append("End (0 Points)"))
        {
            if (ParseHeading(line) is { } heading)
            {
                if (sheet is not null) units.Add(Equip(sheet, items));
                sheet = sheets.FirstOrDefault(s => s.Name.Equals(heading.Name, StringComparison.OrdinalIgnoreCase));
                items = [];
            }
            else if (Bullet().Match(line) is { Success: true } bullet &&
                int.TryParse(bullet.Groups[2].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var count))
            {
                items.Add(new(bullet.Groups[1].Value == "◦", count, bullet.Groups[3].Value));
            }
        }

        return new Army(name, IsYours: true, units);
    }

    /// <summary>Everything the list names, with or without a datasheet. Null when it names no unit.</summary>
    public static ArmyList? ReadList(string text)
    {
        ListedUnit? title = null;
        int? limit = null;
        string? detachments = null;
        string? disposition = null;
        var belowDetachments = false;
        List<ListedUnit> units = [];
        foreach (var line in text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var detachment = Detachment().Match(line);
            if (detachment.Success && int.TryParse(detachment.Groups[2].Value, NumberStyles.None, CultureInfo.InvariantCulture, out _))
            {
                detachments = detachment.Groups[1].Value.Trim();
                disposition = null;
                belowDetachments = true;
                continue;
            }

            var heading = ParseHeading(line);
            if (belowDetachments)
            {
                if (heading is null && !(line.Any(char.IsUpper) && !line.Any(char.IsLower))) disposition = line;
                belowDetachments = false;
            }

            if (heading is null) continue;
            if (title is null) title = heading;
            else if (heading.Name.Equals("Combat Patrol", StringComparison.OrdinalIgnoreCase) ||
                     heading.Name.Equals("Incursion", StringComparison.OrdinalIgnoreCase) ||
                     heading.Name.Equals("Strike Force", StringComparison.OrdinalIgnoreCase)) limit = heading.Points;
            else units.Add(heading);
        }

        return title is null || units.Count == 0 ? null : new ArmyList(title.Name, title.Points, limit)
        {
            Detachments = detachments,
            Disposition = disposition,
            Units = units,
        };
    }

    private static ListedUnit? ParseHeading(string line)
    {
        var match = Heading().Match(line);
        if (!match.Success || !int.TryParse(match.Groups[2].Value.Replace(",", ""), NumberStyles.None, CultureInfo.InvariantCulture, out var points))
            return null;
        var name = match.Groups[1].Value.Trim().Trim('+').Trim();
        return name.Length == 0 ? null : new ListedUnit(name, points);
    }

    /// <summary>A bullet with nested bullets below it is a group of models. Everything else is a weapon.</summary>
    private static Unit Equip(Unit sheet, List<Item> items)
    {
        var models = items.Where((item, i) => !item.Nested && i + 1 < items.Count && items[i + 1].Nested).ToList();
        var carried = items.Where(i => !models.Contains(i, ReferenceEqualityComparer.Instance))
            .ToLookup(i => i.Name, i => i.Count, StringComparer.OrdinalIgnoreCase);

        return sheet with
        {
            Models = Math.Max(1, models.Sum(m => m.Count)),
            Weapons = [.. sheet.Weapons
                .Select(w => w with { Count = CountOf(w) })
                .Where(w => w.Count > 0)],
        };

        // "Bolt Rifle" in the list covers every profile of it on the datasheet: "Bolt Rifle - Focused Fire".
        int CountOf(Weapon weapon) => carried[weapon.Name].Concat(weapon.Name.Contains(" - ") ? carried[weapon.Name.Split(" - ")[0]] : []).Sum();
    }

    [GeneratedRegex(@"^\s*(.+?)\s+\(([\d,]+)\s+Points\)\s*(?:\+{2,}\s*)?$", RegexOptions.IgnoreCase)]
    private static partial Regex Heading();

    [GeneratedRegex(@"^\s*(.+?)\s+\((\d+)\s+Detachment Points\)\s*$", RegexOptions.IgnoreCase)]
    private static partial Regex Detachment();

    [GeneratedRegex(@"^\s*([•◦])\s*(\d+)x\s+(.+?)\s*$")]
    private static partial Regex Bullet();
}
