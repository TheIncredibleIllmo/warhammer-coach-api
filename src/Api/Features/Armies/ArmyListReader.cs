using System.Globalization;
using System.Text.RegularExpressions;

namespace Api.Features.Armies;

/// <summary>Reads a list exported from the official app and keeps the units we have a datasheet for.</summary>
public static partial class ArmyListReader
{
    private sealed record Item(bool Nested, int Count, string Name);

    public static Army Read(string text, IReadOnlyList<Unit> sheets)
    {
        var name = Heading().Match(text) is { Success: true } title ? title.Groups[1].Value : T("My army", "Mi ejército");
        List<Unit> units = [];
        Unit? sheet = null;
        List<Item> items = [];

        foreach (var line in text.Split('\n').Append("End (0 Points)"))
        {
            if (Heading().Match(line) is { Success: true } heading)
            {
                if (sheet is not null) units.Add(Equip(sheet, items));
                sheet = sheets.FirstOrDefault(s => s.Name.Equals(heading.Groups[1].Value, StringComparison.OrdinalIgnoreCase));
                items = [];
            }
            else if (Bullet().Match(line) is { Success: true } bullet)
            {
                items.Add(new(bullet.Groups[1].Value == "◦", int.Parse(bullet.Groups[2].Value, CultureInfo.InvariantCulture), bullet.Groups[3].Value));
            }
        }

        return new Army(name, IsYours: true, units);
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

    [GeneratedRegex(@"^\s*(.+?) \([\d,]+ Points\)\s*$", RegexOptions.Multiline)]
    private static partial Regex Heading();

    [GeneratedRegex(@"^\s*([•◦])\s*(\d+)x\s+(.+?)\s*$")]
    private static partial Regex Bullet();
}
