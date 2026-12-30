using Api.Features.Training.Decks;
using static Api.Features.Lessons.Say;

namespace Api.Features.Lessons.Content;

public static class MoveLesson
{
    public static IEnumerable<Step> Steps(Scene scene)
    {
        var (unit, enemy) = (scene.Holder, scene.Fighter);
        var move = unit.Stats.Move;
        var die = scene.Random.Next(1, 7);
        var reach = enemy.Stats.Move + ChargeDeck.Farthest;

        yield return new("Choose how to move", "Each unit picks one kind of move. Going farther costs you something later in the turn.", "09.02")
        {
            Table =
            [
                new("Stay", "0\". Nothing lost"), new("Normal move", $"{move}\". Shoot and charge as usual"),
                new("Advance", $"{move}\" plus one die. No charge, only Assault weapons shoot"), new("Fall back", $"{move}\", to leave combat. No shooting, no charge"),
            ],
            Ask = new($"{unit.Name} should move, shoot and maybe charge. Which move?", ["Normal move", "Advance", "Fall back"], "Normal move", "Only a normal move keeps shooting and charging open."),
        };
        yield return new("Normal move", "Measure from the front of the base, move, and measure to the front of the base again. You may walk through your own models, but not through enemies.", "09.05")
        {
            Look = [new(unit.Name, "M", $"{move}\"", "for each model")],
            Ask = new($"How far may each model of {unit.Name} go?", [.. Near(move, move + 6, move * 2, move - 2).Select(n => $"{n}\"")], $"{move}\"", $"M is {move}\". You may stop earlier."),
        };
        yield return new("Advance", "In a hurry? Roll one die and add it to the Move. You roll once for the whole unit.", "09.06")
        {
            Look = [new(unit.Name, "M", $"{move}\"", "the usual distance"), new("Your roll", "Die", $"{die}", "rolled just now")],
            Ask = new("How far now?", [.. Near(move + die, move, move + die + 2, move * 2 + die).Select(n => $"{n}\"")], $"{move + die}\"", $"{move} + {die} = {move + die}\". The price: no charge this turn."),
            Tip = "Advance in round one to reach an objective. Later, think twice.",
        };
        yield return new("Do not get stuck", "Within 2\" of an enemy you are locked in combat. A normal move or an advance must end farther away than that.", "03.04")
        {
            Ask = new("May a normal move end 1\" from an enemy?", YesNo, No, "That would be combat, and only a charge gets you there."),
        };
        yield return new("Stay together", "After every move, each model needs a mate within 2\", and the whole unit must fit within 9\".", "03.03")
        {
            Ask = new("One model ends 3\" away from its nearest mate. Is that allowed?", YesNo, No, "Its nearest mate must be within 2\". Move it closer."),
            Tip = "Put the models down in a loose clump. It is easy to check and quick to move.",
        };
        yield return new("Look at the danger", "Before you stop, ask what can reach you. An enemy can move and then charge up to 12\".", "11.02")
        {
            Look = [new($"Enemy {enemy.Name}", "M", $"{enemy.Stats.Move}\"", "its move"), new("Any charge", "Up to", $"{ChargeDeck.Farthest}\"", "two sixes")],
            Ask = new("How close is too close?", [.. Near(reach, enemy.Stats.Move, ChargeDeck.Farthest, reach + 6).Select(n => $"{n}\"")], $"{reach}\"", $"{enemy.Stats.Move} + {ChargeDeck.Farthest} = {reach}\". Beyond that, it cannot charge you next turn."),
        };
        yield return new("End in cover", "Terrain is your best friend. Infantry inside a ruin is harder to hit. And if it has not shot this turn or the last, it is hidden: only enemies within 15\" can see it.", "13.09")
        {
            Ask = new($"{unit.Name} waits in a ruin and has not shot this turn or the last. An enemy is 18\" away. Can it see them?", YesNo, No, "It is farther than 15\", so the unit is hidden. What cannot be seen cannot be shot."),
            Tip = "If a unit has nothing good to do, hide it.",
        };
    }
}
