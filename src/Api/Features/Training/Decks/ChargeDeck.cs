using static Api.Features.Training.Decks.Call;

namespace Api.Features.Training.Decks;

public static class ChargeDeck
{
    /// <summary>The longest charge, in inches: two sixes.</summary>
    public const int Farthest = 12;

    private static readonly double[] Distances = [3, 5.5, 8, 10];

    private static readonly int[] Rolls = [4, 6, 7, 9, 11];

    private static readonly Call[] Calls =
    [
        new("fights-first", "Your unit made its charge", "What does it gain this turn?", ["It fights first", "An extra attack", "A better save"], "It fights first", "Units that charged fight before units that did not. That is the reward for the risk.", "11.04"),
        new("failed", "The charge roll is too low to reach the enemy", "What happens to your unit?", ["It stays where it is", "It moves halfway", "It is battle-shocked"], "It stays where it is", "A failed charge does not move at all. Ask yourself what happens to the unit if it fails.", "11.02"),
        new("engaged", "Your unit is already in combat", "Can it declare a charge?", YesNo, No, "Only units that are free of the enemy can charge.", "11.02"),
    ];

    public static IEnumerable<Card> Cards() =>
        Distances.Select(BuildDistance).Concat(Rolls.Select(BuildOdds)).Concat(Calls.Select(c => c.ToCard("charge")));

    /// <summary>The roll must cover the whole gap to the target. Ending within 2" of it is not enough.</summary>
    public static int Needed(double distance) => (int)Math.Ceiling(distance);

    /// <summary>The chance, in whole percent, that two dice add up to at least <paramref name="needed"/>.</summary>
    public static int Odds(int needed)
    {
        var good = Enumerable.Range(1, 6).Sum(first => Enumerable.Range(1, 6).Count(second => first + second >= needed));
        return (int)Math.Round(good * 100 / 36.0);
    }

    private static Card BuildDistance(double distance)
    {
        var needed = Needed(distance);
        var text = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{distance}");

        return new Card(
            $"charge-distance-{text.Replace('.', '_')}", "charge", "What must your two dice add up to?",
            [new("Enemy is", $"{text}\" away")],
            [.. new[] { needed - 2, needed - 1, needed, needed + 1 }.Where(n => n > 0).Select(n => $"{n} or more")], $"{needed} or more",
            $"The roll has to cover the whole gap, so {text}\" needs {needed}. That works about {Odds(needed)}% of the time.", "11.04");
    }

    private static Card BuildOdds(int needed)
    {
        int[] others = needed > 7 ? [needed - 4, needed - 2] : [needed + 2, needed + 4];

        return new Card(
            $"charge-odds-{needed}", "charge", "How often does this charge work?",
            [new("You need", $"{needed}+"), new("Dice", "2")],
            [.. others.Append(needed).Order().Select(n => $"About {Odds(n)}%")], $"About {Odds(needed)}%",
            $"Two dice reach {needed} about {Odds(needed)}% of the time. Seven is the tipping point, at {Odds(7)}%.", "11.02");
    }
}
