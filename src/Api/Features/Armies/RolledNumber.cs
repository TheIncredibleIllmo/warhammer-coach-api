using System.Globalization;
using System.Text.RegularExpressions;

namespace Api.Features.Armies;

/// <summary>A number on a datasheet that is rolled, such as "D6", "2D6" or "D3+3" (core rules 01.05).</summary>
public sealed partial record RolledNumber(int Dice, int Sides, int Plus)
{
    /// <summary>Null when it is not written like that, or the dice have other sides than 3 or 6. Never a guess.</summary>
    public static RolledNumber? Parse(string? printed)
    {
        if (printed is null) return null;
        var match = Format().Match(printed);
        if (!match.Success) return null;
        var count = match.Groups["count"].Value;
        var plus = match.Groups["plus"].Value;
        if ((count.Length > 0 && (!int.TryParse(count, NumberStyles.None, CultureInfo.InvariantCulture, out var n) || n is < 1 or > 9))
            || (plus.Length > 0 && (!int.TryParse(plus, NumberStyles.None, CultureInfo.InvariantCulture, out var p) || p > 20)))
            return null;
        return new(count.Length == 0 ? 1 : int.Parse(count, CultureInfo.InvariantCulture),
            int.Parse(match.Groups["sides"].Value, CultureInfo.InvariantCulture),
            plus.Length == 0 ? 0 : int.Parse(plus, CultureInfo.InvariantCulture));
    }

    public double Average => Dice * (Sides + 1) / 2.0 + Plus;

    /// <summary>Every number it can give, with its chance.</summary>
    public IReadOnlyDictionary<int, double> Outcomes
    {
        get
        {
            Dictionary<int, double> sums = new() { [Plus] = 1 };
            for (var die = 0; die < Dice; die++)
                sums = sums.SelectMany(sum => Enumerable.Range(1, Sides).Select(face => (Sum: sum.Key + face, Chance: sum.Value / Sides)))
                    .GroupBy(s => s.Sum).ToDictionary(g => g.Key, g => g.Sum(s => s.Chance));
            return sums;
        }
    }

    /// <summary>The dice alone, without <see cref="Plus"/>. A D3 shows 1 to 3.</summary>
    public IReadOnlyList<int> Throw(Random random) =>
        [.. Enumerable.Range(0, Dice).Select(_ => Sides == 3 ? (random.Next(1, 7) + 1) / 2 : random.Next(1, 7))];

    [GeneratedRegex(@"^(?<count>[0-9]*)D(?<sides>[36])(?:\+(?<plus>[0-9]+))?\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Format();
}
