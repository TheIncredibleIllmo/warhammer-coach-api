using Api.Features.Stratagems;
using static Api.Features.Training.Decks.Call;

namespace Api.Features.Training.Decks;

/// <summary>Which trick fits the moment, and in whose turn. Built from the list of stratagems.</summary>
public static class StratagemDeck
{
    private static readonly IReadOnlyList<string> Turns = [Stratagem.YourTurn, Stratagem.TheirTurn, Stratagem.EitherTurn];

    private static readonly Call[] Calls =
    [
        new("one-unit", "You used a stratagem on your squad this phase", "May you use a different one on the same squad now?", YesNo, No, "A unit can only get one stratagem in a phase.", "15.01"),
        new("shocked", "Your squad is battle-shocked", "May you use a stratagem on it?", YesNo, No, "You cannot use stratagems on a battle-shocked unit. Another reason to pass that roll.", "01.07"),
        new("bravery-late", "Your unit has just failed its battle-shock roll", "Can Insane Bravery still save it?", YesNo, No, "It must come before the roll. Decide first, then roll.", "15.04"),
        new("next-phase", "You used Command Re-roll in your Shooting phase", "May you use it again in your Charge phase?", YesNo, Yes, "Each stratagem works once in every phase, as long as you can pay.", "15.01"),
    ];

    public static IEnumerable<Card> Cards() =>
        Stratagem.All.Select(BuildMoment).Concat(Stratagem.All.Select(BuildTurn)).Concat(Calls.Select(c => c.ToCard("stratagem")));

    /// <summary>
    /// The wrong options belong to another phase, so only one can be right. Command Re-roll works everywhere
    /// and is never offered as a wrong option.
    /// </summary>
    private static Card BuildMoment(Stratagem right)
    {
        var others = Stratagem.All.Where(s => s.Phase != right.Phase && s.Phase != "Any" && s.Turn != right.Turn).Take(2)
            .Concat(Stratagem.All.Where(s => s.Phase != right.Phase && s.Phase != "Any"))
            .Distinct().Take(2);

        return new Card(
            $"stratagem-moment-{right.Id}", "stratagem", "Which stratagem fits?",
            [new("Situation", right.Moment)],
            [.. others.Append(right).Select(s => s.Name).Order()], right.Name, $"{right.Does} It costs {right.Cost} CP.", right.Rule);
    }

    private static Card BuildTurn(Stratagem stratagem) =>
        new($"stratagem-turn-{stratagem.Id}", "stratagem", "When can you use it?",
            [new("Stratagem", stratagem.Name)], Turns, stratagem.Turn,
            $"{stratagem.Name}: {stratagem.Turn.ToLowerInvariant()}, {(stratagem.Phase == "Any" ? "any phase" : $"{stratagem.Phase} phase")}.", stratagem.Rule);
}
