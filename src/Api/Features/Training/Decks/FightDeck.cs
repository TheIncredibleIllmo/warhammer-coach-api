using static Api.Features.Training.Decks.Call;

namespace Api.Features.Training.Decks;

/// <summary>Who fights, when, and what a unit may do around it.</summary>
public static class FightDeck
{
    private const string You = "You";
    private const string Opponent = "Your opponent";

    private static readonly IReadOnlyList<string> Players = [You, Opponent];

    private static readonly Call[] Calls =
    [
        new("both-sides", "It is your turn and an enemy unit is locked in combat with yours", "Does the enemy unit fight too?", YesNo, Yes, "Both players fight in every Fight phase, so expect them to hit back.", "12.04"),
        new("after-charger", "Your only unit that charged has fought. Nobody else fights first", "Who picks the next unit to fight?", Players, Opponent, "After your charger, the choice passes to your opponent. Then you take turns.", "12.04"),
        new("no-charge", "It is your turn and no unit on the table fights first", "Who picks the first unit to fight?", Players, You, "Picking starts with the player whose turn it is. Start with the fight that matters most.", "12.04"),
        new("must-fight", "Your unit is in combat but you would rather wait", "May you skip its fight?", YesNo, No, "Every unit that can fight must fight. Only the small moves before and after are optional.", "12.04"),
        new("pile-in", "The Fight phase starts and your unit is in combat", "How far may its models step closer first?", ["1\"", "3\"", "6\""], "3\"", "Piling in is up to 3\", towards the enemy. It brings more models into the fight.", "12.03"),
        new("base-contact", "One of your models already touches an enemy model", "Can it move when you pile in?", YesNo, No, "Models that touch the enemy are pinned. Move the ones behind them.", "12.03"),
        new("one-weapon", "Your model has a fist and a sword", "How many melee weapons does it attack with?", ["One", "Both"], "One", "In combat each model picks one melee weapon. When shooting it may use several.", "04.01"),
        new("order", "The Fight phase begins", "What happens first?", ["Units step closer", "Chargers attack", "Everybody attacks"], "Units step closer", "Both players pile in first. Only then does anybody attack.", "12.02"),
        new("consolidate", "Your unit has fought. No enemy is within 3\", but an objective is", "Can it step onto the objective?", YesNo, Yes, "With nobody left close by, the last 3\" may take you onto an objective. That wins games.", "12.08"),
    ];

    public static IEnumerable<Card> Cards() => Calls.Select(c => c.ToCard("fight"));
}
