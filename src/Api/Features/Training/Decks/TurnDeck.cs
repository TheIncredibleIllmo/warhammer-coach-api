using static Api.Features.Training.Decks.Call;

namespace Api.Features.Training.Decks;

/// <summary>The five phases, and what one choice does to the next.</summary>
public static class TurnDeck
{
    private static readonly string[] Phases = ["Command", "Movement", "Shooting", "Charge", "Fight"];

    private static readonly Call[] Calls =
    [
        new("advance-charge", "Your unit advanced", "Can it charge this turn?", YesNo, No, "Advancing buys distance and costs you the charge.", "09.06"),
        new("advance-assault", "Your unit advanced and has Assault weapons", "Can it shoot those weapons?", YesNo, Yes, "Assault weapons are made for this. Only they can fire after an advance.", "10.05"),
        new("advance-shoot", "Your unit advanced and has no Assault weapons", "Can it shoot?", YesNo, No, "After an advance, only Assault weapons can fire.", "10.04"),
        new("fallback-shoot", "Your unit fell back from combat", "Can it shoot this turn?", YesNo, No, "Falling back gets the unit out, but it gives up shooting and charging.", "09.07"),
        new("fallback-charge", "Your unit fell back from combat", "Can it charge this turn?", YesNo, No, "Falling back gives up both shooting and charging for the turn.", "09.07"),
        new("charge-range", "The nearest enemy is 13\" away", "Can your unit declare a charge?", YesNo, No, "You need an enemy within 12\" to declare one.", "11.02"),
        new("charge-first", "Your unit just made a charge move", "Does it fight before units that did not charge?", YesNo, Yes, "A charging unit gains Fights First until the end of the turn.", "11.04"),
        new("shoot-engaged", "Enemy infantry is locked in combat with your squad", "Can another of your squads shoot at it?", YesNo, No, "Units that are engaged are off limits as targets. Monsters and vehicles have their own exception.", "04.02"),
        new("shock-action", "Your unit is battle-shocked", "Can it start an action?", YesNo, No, "A battle-shocked unit cannot start actions, and it holds no ground either.", "16.01"),
        new("shock-half", "Your unit of 10 has 5 models left", "Does it take a battle-shock roll in your Command phase?", YesNo, Yes, "Exactly half counts. The roll is for units at half-strength or below.", "08.03"),
        new("shock-tank", "Your tank had 16 wounds and has 8 left", "Does it take a battle-shock roll in your Command phase?", YesNo, Yes, "A single model counts its wounds. Exactly half is enough for the roll.", "08.03"),
        new("command-points", "It is your opponent's Command phase", "Do you gain a Command Point?", YesNo, Yes, "Both players gain one in every Command phase, so spend them on both turns.", "08.02"),
        new("stratagem-twice", "You already used Command Re-roll this phase", "Can you use it again this phase?", YesNo, No, "Each player can use the same stratagem only once per phase.", "15.01"),
    ];

    public static IEnumerable<Card> Cards() => Calls.Select(c => c.ToCard("turn")).Concat(Phases.Skip(1).Select(BuildOrder));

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
