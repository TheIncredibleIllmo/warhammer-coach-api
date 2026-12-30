using static Api.Features.Lessons.Say;

namespace Api.Features.Lessons.Content;

public static class ObjectiveLesson
{
    public static IEnumerable<Step> Steps(Scene scene)
    {
        var (yours, theirs) = (scene.Holder, scene.Fighter);
        var winner = yours.Control.CompareTo(theirs.Control) switch { > 0 => You, < 0 => Opponent, _ => "Nobody" };

        yield return new("What is an objective?", "A piece of terrain that your mission marks as important, such as a ruin. A model holds it by standing inside that terrain. Most missions give points for this, so it is how you win.", "14.01")
        {
            Ask = new("What wins most matches?", ["Holding objectives", "Removing the most models"], "Holding objectives", "Removing models helps, because the dead hold nothing. But the ground gives the points."),
        };
        yield return new("Count your side", "Add up the Objective Control (OC) of every model that is inside.", "14.02")
        {
            Look = [new(yours.Name, "Models inside", $"{yours.Models}", "all of them"), new(yours.Name, "OC", $"{yours.Stats.Control}", "for each model")],
            Ask = new("What is your total?", Near(yours.Control, yours.Models, yours.Control + 3, yours.Stats.Control), $"{yours.Control}", $"{yours.Models} × {yours.Stats.Control} = {yours.Control}."),
        };
        yield return new("Compare", $"An enemy {theirs.Name} stands there as well. The side with the higher total controls the objective.", "14.02")
        {
            Look =
            [
                new("You", yours.Name, $"{yours.Control}", "your total"),
                new("Enemy", theirs.Name, $"{theirs.Control}", $"{theirs.Models} × OC {theirs.Stats.Control}"),
            ],
            Ask = new("Who controls it?", [You, Opponent, "Nobody"], winner, $"{yours.Control} against {theirs.Control}. {(winner == "Nobody" ? "A tie belongs to nobody." : "The higher total wins, no matter how strong the units are.")}"),
        };
        yield return new("A tie", "If both totals are the same, nobody controls it.", "14.02")
        {
            Ask = new("You have 5 and they have 5. You bring one more model with OC 1. Who controls it?", [You, Opponent, "Nobody"], You, "6 against 5. One model can decide it."),
        };
        yield return new("Shaken units count for nothing", "A battle-shocked unit has no Objective Control until it recovers.", "01.07")
        {
            Look = [new(yours.Name, "OC", "0", "while it is battle-shocked"), new($"Enemy {theirs.Name}", "Total", $"{theirs.Control}", "still counts")],
            Ask = new("Your unit is battle-shocked. Who controls the objective now?", [You, Opponent, "Nobody"], Opponent, $"0 against {theirs.Control}."),
            Tip = "Keep a second unit close to an important objective.",
        };
        yield return new("When do you check?", "At the end of every phase and every turn. So the owner can change in the middle of a turn.", "14.02")
        {
            Ask = new("You win an objective in the Fight phase. Does it count for this turn?", YesNo, Yes, "You check at the end of the Fight phase, and again at the end of the turn."),
        };
        yield return new("When do points come?", "Your mission card says it. Most main missions pay at the end of YOUR Command phase, from round two. That is one full enemy turn after you took the objective.", "Mission deck")
        {
            Table =
            [
                new("Your turn", "Take the objective"), new("Their turn", "Survive on it", true), new("Your next Command phase", "Collect the points"),
            ],
            Ask = new("What matters most after you take an objective?", ["Still standing there next turn", "Running to the next one"], "Still standing there next turn", "Points come later, so what you leave there must survive their turn."),
            Tip = "Put a tough or hidden unit on it, with a second one close by.",
        };
    }
}
