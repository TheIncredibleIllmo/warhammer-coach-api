namespace Api.Features.Training.Decks;

public static class ControlDeck
{
    private const string You = "You";
    private const string Opponent = "Opponent";
    private const string Nobody = "Nobody";

    private static readonly Standoff[] Standoffs =
    [
        new(new(5, 1), new(3, 1)), new(new(5, 1), new(5, 1)), new(new(5, 2), new(9, 1)), new(new(3, 1), new(1, 4)),
        new(new(1, 4), new(4, 1)), new(new(10, 2), new(1, 8)), new(new(2, 3), new(5, 1)),
        new(new(10, 1, true), new(1, 1)), new(new(3, 1), new(10, 2, true)), new(new(5, 2, true), new(5, 2, true)),
    ];

    public sealed record Force(int Models, int Control, bool Shocked = false)
    {
        public int Level => Shocked ? 0 : Models * Control;
    }

    public sealed record Standoff(Force Yours, Force Theirs);

    public static IEnumerable<Card> Cards() => Standoffs.Select(Build);

    public static string Winner(Standoff standoff) =>
        standoff.Yours.Level.CompareTo(standoff.Theirs.Level) switch
        {
            > 0 => You,
            < 0 => Opponent,
            _ => Nobody,
        };

    private static Card Build(Standoff standoff)
    {
        var (yours, theirs) = standoff;
        var shock = yours.Shocked || theirs.Shocked ? "A battle-shocked unit counts for nothing. " : "";
        var tie = yours.Level == theirs.Level ? " A tie leaves it uncontrolled, unless someone had secured it." : "";

        return new Card(
            $"control-{Code(yours)}-{Code(theirs)}",
            "control",
            "Who controls the objective?",
            [new("Your unit", Describe(yours)), new("Enemy unit", Describe(theirs))],
            [You, Opponent, Nobody], Winner(standoff),
            $"{shock}Add up Objective Control: you have {yours.Level}, they have {theirs.Level}.{tie}", "14.02");
    }

    private static string Code(Force force) => $"{force.Models}x{force.Control}{(force.Shocked ? "s" : "")}";

    private static string Describe(Force force)
    {
        var models = force.Models == 1 ? "1 model" : $"{force.Models} models";
        return $"{models}, OC {force.Control}{(force.Shocked ? ", battle-shocked" : "")}";
    }
}
