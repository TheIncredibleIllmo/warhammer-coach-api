using static Api.Features.Training.Decks.Call;

namespace Api.Features.Training.Decks;

public static class MoveDeck
{
    /// <summary>Enemies this close, in inches, are locked in combat with you.</summary>
    public const double EngagementRange = 2;

    private const double NearestMate = 2;
    private const double FarthestMate = 9;

    private static readonly Order[] Orders =
    [
        new(6, "Normal move", null), new(6, "Advance", 4), new(5, "Advance", 1), new(12, "Advance", 6),
        new(5, "Fall back", null), new(6, "Remain stationary", null),
    ];

    private static readonly Spacing[] Spacings = [new(2, 8), new(3, 6), new(1, 10), new(2, 9)];

    private static readonly double[] Gaps = [1, 2, 2.5];

    private static readonly Call[] Calls =
    [
        new("through-friends", "One of your own squads stands in the way", "Can your unit move through it?", YesNo, Yes, "Friendly models never block you. Enemy models do.", "03.01"),
        new("wall-infantry", "A tall ruin wall is in front of your infantry", "Can it walk through the wall?", YesNo, Yes, "Infantry may pass straight through dense terrain such as ruins.", "13.06"),
        new("wall-vehicle", "A 5\" high ruin wall is in front of your tank", "Can it drive through the wall?", YesNo, No, "Big models only drive through parts up to 2\" high. Here it must climb over, which costs distance, or go around.", "13.06"),
        new("normal-engaged", "An enemy is locked in combat with your unit", "Can your unit make a normal move?", YesNo, No, "Engaged units can stay or fall back. A normal move starts free of the enemy.", "09.05"),
        new("fallback-shocked", "Your unit is battle-shocked and locked in combat. It falls back", "What must you roll first?", ["One die for each model", "Two dice for the unit", "Nothing"], "One die for each model", "A shaken unit flees in panic. Each die that shows 1 or 2 hurts it. Calm units leave without a roll.", "09.07"),
        new("measure", "You are not sure an enemy is in range", "May you measure before you decide?", YesNo, Yes, "You can measure any distance at any time. Do it before every move.", "01.04"),
    ];

    public sealed record Order(int Move, string Type, int? Roll);

    public sealed record Spacing(double Nearest, double Farthest);

    public static IEnumerable<Card> Cards() =>
        Orders.Select(BuildOrder)
            .Concat(Spacings.Select(BuildSpacing))
            .Concat(Gaps.Select(BuildGap))
            .Concat(Calls.Select(c => c.ToCard("move")));

    /// <summary>The farthest each model may travel, in inches.</summary>
    public static int Reach(Order order) => order.Type == "Remain stationary" ? 0 : order.Move + (order.Roll ?? 0);

    /// <summary>Every model needs a mate close by, and nobody may be too far from anyone else.</summary>
    public static bool InCoherency(Spacing spacing) =>
        spacing.Nearest <= NearestMate && spacing.Farthest <= FarthestMate;

    public static bool Engaged(double gap) => gap <= EngagementRange;

    private static Card BuildOrder(Order order)
    {
        List<Fact> facts = [new("Move", $"{order.Move}\""), new("You chose", order.Type)];
        if (order.Roll is { } roll) facts.Add(new("Advance roll", $"{roll}"));

        var (why, rule) = order.Type switch
        {
            "Advance" => ($"Advancing adds the roll: {order.Move} + {order.Roll}. The price is your charge this turn.", "09.06"),
            "Fall back" => ("Falling back uses your normal Move. The price is shooting and charging this turn.", "09.07"),
            "Normal move" => ("A normal move is exactly the Move on the datasheet.", "09.05"),
            _ => ("Standing still means no model moves at all.", "09.04"),
        };
        int[] distances = [0, order.Move, order.Move + (order.Roll ?? 3), order.Move * 2];

        return new Card(
            $"move-{order.Type.Split(' ')[0].ToLowerInvariant()}-{order.Move}-{order.Roll ?? 0}", "move",
            "How far can each model go?", facts, [.. distances.Distinct().Select(d => $"{d}\"")], $"{Reach(order)}\"", why, rule);
    }

    private static Card BuildSpacing(Spacing spacing) =>
        new($"move-coherency-{spacing.Nearest}-{spacing.Farthest}", "move", "Is the unit close enough together?",
            [new("Nearest mate", $"{spacing.Nearest}\""), new("Farthest mate", $"{spacing.Farthest}\"")],
            YesNo, InCoherency(spacing) ? Yes : No,
            "Each model needs a mate within 2\", and all of them must fit within 9\" of each other.", "03.03");

    private static Card BuildGap(double gap) =>
        new($"move-engaged-{gap.ToString(System.Globalization.CultureInfo.InvariantCulture).Replace('.', '_')}", "move",
            "Are the two units locked in combat?",
            [new("Gap to the enemy", string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{gap}\""))],
            YesNo, Engaged(gap) ? Yes : No, "Units are engaged at 2\" or less. A normal move must end farther away than that.", "03.04");
}
