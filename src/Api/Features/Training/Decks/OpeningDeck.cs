using static Api.Features.Training.Decks.Call;

namespace Api.Features.Training.Decks;

/// <summary>Your first turn: what is safe, what can wait and what wins.</summary>
public static class OpeningDeck
{
    private static readonly Threat[] Threats = [new(6, 17), new(6, 19), new(12, 22), new(5, 18)];

    private static readonly Call[] Calls =
    [
        new("reserves", "It is the first battle round and a unit waits in reserve", "Can it arrive in your Movement phase?", YesNo, No, "Reserves normally arrive from the second round. Plan your first turn without them.", "20.03"),
        new("hidden", "Your infantry stands in a ruin and did not shoot this turn or the last. An enemy is 18\" away", "Can the enemy see it?", YesNo, No, "Quiet infantry in a ruin stays hidden beyond 15\". A safe place to wait.", "13.09"),
        new("hidden-shot", "Your infantry stands in a ruin and shot this turn", "Is it still hidden?", YesNo, No, "Shooting gives it away, this turn and the next. Decide if the shots are worth it.", "13.09"),
        new("points", "You took an objective this turn. Most main missions pay at the end of your Command phase", "When do you get the points?", ["Right now", "In your next turn"], "In your next turn", "You must still hold it after your opponent's turn. Leave somebody there who can survive.", "Mission deck"),
        new("priority", "You can hold an objective, or chase a kill in the open", "What does the coach advise?", ["Hold the objective", "Chase the kill"], "Hold the objective", "Most missions pay for ground you hold. A kill that leaves you in the open often costs more than it earns.", "14.02"),
        new("focus", "Three squads can shoot. Two enemy units are in range", "What does the coach advise?", ["Finish one unit", "Spread the shots"], "Finish one unit", "A damaged unit fights and scores until it is gone. One dead unit beats two wounded ones.", "10.02"),
        new("spend", "You have 1 Command Point and nothing important is at stake", "What does the coach advise?", ["Keep it", "Spend it now"], "Keep it", "A point kept can save your best unit in your opponent's turn.", "15.01"),
    ];

    public sealed record Threat(int Move, int Distance);

    public static IEnumerable<Card> Cards() => Threats.Select(Build).Concat(Calls.Select(c => c.ToCard("opening")));

    /// <summary>A unit can move and then charge up to 12". Beyond that, it cannot reach you this turn.</summary>
    public static bool CanReach(Threat threat) => threat.Move + ChargeDeck.Farthest >= threat.Distance;

    private static Card Build(Threat threat) =>
        new($"opening-threat-{threat.Move}-{threat.Distance}", "opening", "Could it charge you next turn?",
            [new("Enemy Move", $"{threat.Move}\""), new("Distance", $"{threat.Distance}\"")],
            YesNo, CanReach(threat) ? Yes : No,
            $"Add its Move to the longest charge: {threat.Move} + {ChargeDeck.Farthest} = {threat.Move + ChargeDeck.Farthest}\". Stay farther away than that to be safe.", "11.02");
}
