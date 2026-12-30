namespace Api.Features.Training.Decks;

public static class ControlDeck
{
    private static string You => T("You", "Tú");
    private static string Opponent => T("Opponent", "El rival");
    private static string Nobody => T("Nobody", "Nadie");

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
        var shock = yours.Shocked || theirs.Shocked ? T("A battle-shocked unit counts for nothing. ", "Una unidad acobardada no cuenta nada. ") : "";
        var tie = yours.Level == theirs.Level ? T(" A tie leaves it uncontrolled, unless someone had secured it.", " Con un empate no lo controla nadie, a menos que alguien lo haya asegurado antes.") : "";

        return new Card(
            $"control-{Code(yours)}-{Code(theirs)}",
            "control",
            T("Who controls the objective?", "¿Quién controla el objetivo?"),
            [new(T("Your unit", "Tu unidad"), Describe(yours)), new(T("Enemy unit", "Unidad enemiga"), Describe(theirs))],
            [You, Opponent, Nobody], Winner(standoff),
            T($"{shock}Add up Objective Control: you have {yours.Level}, they have {theirs.Level}.{tie}", $"{shock}Suma el Control de Objetivos: tú tienes {yours.Level}, tu rival tiene {theirs.Level}.{tie}"), "14.02");
    }

    private static string Code(Force force) => $"{force.Models}x{force.Control}{(force.Shocked ? "s" : "")}";

    private static string Describe(Force force)
    {
        var models = force.Models == 1 ? T("1 model", "1 miniatura") : T($"{force.Models} models", $"{force.Models} miniaturas");
        return T($"{models}, OC {force.Control}{(force.Shocked ? ", battle-shocked" : "")}", $"{models}, OC {force.Control}{(force.Shocked ? ", acobardada" : "")}");
    }
}
