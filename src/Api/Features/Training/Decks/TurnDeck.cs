namespace Api.Features.Training.Decks;

/// <summary>Judgement calls, written in our own words. Never paste rulebook text here.</summary>
public static class TurnDeck
{
    private const string Yes = "Yes";
    private const string No = "No";

    private static readonly string[] Phases = ["Command", "Movement", "Shooting", "Charge", "Fight"];

    private static readonly Call[] Calls =
    [
        new("advance-charge", "Your unit advanced", "Can it charge this turn?", No, "Advancing buys distance and costs you the charge.", "09.06"),
        new("advance-assault", "Your unit advanced and has Assault weapons", "Can it shoot those weapons?", Yes, "Assault weapons are made for this. Only they can fire after an advance.", "10.05"),
        new("advance-shoot", "Your unit advanced and has no Assault weapons", "Can it shoot?", No, "After an advance, only Assault weapons can fire.", "10.04"),
        new("fallback-shoot", "Your unit fell back from combat", "Can it shoot this turn?", No, "Falling back gets the unit out, but it gives up shooting and charging.", "09.07"),
        new("fallback-charge", "Your unit fell back from combat", "Can it charge this turn?", No, "Falling back gives up both shooting and charging for the turn.", "09.07"),
        new("charge-range", "The nearest enemy is 13\" away", "Can your unit declare a charge?", No, "You need an enemy within 12\" to declare one.", "11.02"),
        new("charge-first", "Your unit just made a charge move", "Does it fight before units that did not charge?", Yes, "A charging unit gains Fights First until the end of the turn.", "11.04"),
        new("shoot-engaged", "Enemy infantry is locked in combat with your squad", "Can another of your squads shoot at it?", No, "Units that are engaged are off limits as targets. Monsters and vehicles have their own exception.", "04.02"),
        new("shock-action", "Your unit is battle-shocked", "Can it start an action?", No, "A battle-shocked unit cannot start actions, and it holds no ground either.", "16.01"),
        new("shock-half", "Your unit of 10 has 5 models left", "Does it take a battle-shock roll in your Command phase?", Yes, "Exactly half counts. The roll is for units at half-strength or below.", "08.03"),
        new("command-points", "It is your opponent's Command phase", "Do you gain a Command Point?", Yes, "Both players gain one in every Command phase, so spend them on both turns.", "08.02"),
        new("stratagem-twice", "You already used Command Re-roll this phase", "Can you use it again this phase?", No, "Each player can use the same stratagem only once per phase.", "15.01"),
    ];

    private sealed record Call(string Id, string Situation, string Question, string Answer, string Why, string Rule);

    public static IEnumerable<Card> Cards() => Calls.Select(Build).Concat(Phases.Skip(1).Select(BuildOrder));

    private static Card Build(Call call) =>
        new($"turn-{call.Id}", "turn", call.Question, [new("Situation", call.Situation)], [Yes, No], call.Answer, call.Why, call.Rule);

    private static Card BuildOrder(string next)
    {
        var current = Phases[Array.IndexOf(Phases, next) - 1];

        return new Card(
            $"turn-after-{current.ToLowerInvariant()}",
            "turn",
            "Which phase comes next?",
            [new("You just finished", $"{current} phase")],
            [.. Phases.Where(p => p != current)], next, $"A turn runs {string.Join(", ", Phases)}.", "07.02");
    }
}
