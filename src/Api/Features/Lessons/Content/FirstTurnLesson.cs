using Api.Features.Armies;
using Api.Features.Training.Decks;
using static Api.Features.Lessons.Say;

namespace Api.Features.Lessons.Content;

/// <summary>Advice from the coach, worked out from the numbers of the player's own units.</summary>
public static class FirstTurnLesson
{
    /// <summary>An enemy that arrives from reserve must stay farther away than 8", so its charge needs this much.</summary>
    private const int ReserveCharge = 9;

    public static IEnumerable<Step> Steps(Scene scene)
    {
        var (army, holder) = (scene.Army, scene.Holder);
        var (move, gap) = (holder.Stats.Move, holder.Stats.Move + 3);
        var odds = (int)Math.Round((7 - 3) * 100 / 6.0);
        var fast = army.Units.MaxBy(u => u.Stats.Move)!;
        var reach = fast.Stats.Move + ChargeDeck.Farthest;
        var waiting = army.With("DEEP STRIKE");

        yield return new("Three goals", "Nobody wins in the first turn, but many lose their best unit there. Keep it simple.", "14.02")
        {
            Table = [new("1", "Stand on objectives, or close to them"), new("2", "Keep your important units alive"), new("3", "Be ready for your second turn")],
            Ask = new("What does a good first turn look like?", ["Safe, and close to objectives", "Far forward, shooting everything"], "Safe, and close to objectives", "Most points start in round two. Your units must still be there."),
        };
        yield return new("A job for every unit", "Give each unit one job before you start. Then every move is easy to decide.", "14.02")
        {
            Table = [.. army.Units.Select(u => new Row(u.Name, Job(u, holder)))],
            Ask = new("Who should stand on the nearest objective?", [.. army.Units.Take(3).Append(holder).Distinct().Select(u => u.Name)], holder.Name,
                $"{holder.Name} counts for {holder.Control} there, the most of your squads."),
        };
        if (waiting.Count > 0)
        {
            yield return new("Who can arrive later?", "Units with Deep Strike may wait in reserve and land almost anywhere, more than 8\" from every enemy. Normally from round two.", "24.09")
            {
                Look = [new("You can keep back", "Units", $"{waiting.Count}", string.Join(", ", waiting.Select(u => u.Name)))],
                Ask = new($"A unit lands just outside 8\" and charges. It needs {ReserveCharge}. Will it usually work?", YesNo, No, $"It works about {ChargeDeck.Odds(ReserveCharge)} times out of 100. Land where the unit is useful even if the charge fails."),
                Tip = "Do not keep everything back. You need units on the objectives in round two.",
            };
        }

        yield return new("Move onto the objective", $"The nearest objective is {gap}\" away and {holder.Name} moves {move}\". An advance adds one die.", "09.06")
        {
            Look = [new(holder.Name, "M", $"{move}\"", "a normal move"), new("The objective", "Distance", $"{gap}\"", "from your front model")],
            Ask = new("What must the die show?", ["2 or more", "3 or more", "6"], "3 or more", $"{gap} - {move} = 3. That works about {odds} times out of 100."),
            Tip = "Round one is the best time to advance. There is rarely anything to charge.",
        };
        yield return new("Stay out of reach", $"Ask of every unit: what could charge it next turn? Your own fastest unit is {fast.Name}. Expect something like it on the other side.", "11.02")
        {
            Look = [new(fast.Name, "M", $"{fast.Stats.Move}\"", "its move"), new("Any charge", "Up to", $"{ChargeDeck.Farthest}\"", "two sixes")],
            Ask = new("How far away is really safe?", [.. Near(reach + 1, ChargeDeck.Farthest, fast.Stats.Move + 6).Select(n => $"{n}\"")], $"{reach + 1}\"",
                $"{fast.Stats.Move} + {ChargeDeck.Farthest} = {reach}\", so {reach + 1}\" is out of reach. Two sixes are rare, so being a little closer is a fair risk."),
        };
        yield return new("Shoot, or stay hidden?", "Infantry in terrain that does not shoot stays hidden: only enemies within 15\" can see it. Shooting gives it away, for this turn and the next.", "13.09")
        {
            Ask = new($"{holder.Name} could fire a few shots at a tank, or stay hidden on the objective. What does the coach advise?", ["Stay hidden", "Shoot"], "Stay hidden", "A few weak shots change little. A living squad on the objective gives points in every round."),
            Tip = "Shoot with units that can remove something, or that are seen anyway.",
        };
        yield return new("Before you say \"your turn\"", "Go through this list. It takes ten seconds and saves matches.", "07.02")
        {
            Table =
            [
                new("Every unit moved?", "You cannot go back"), new("Squads together?", "A mate within 2\", all within 9\""),
                new("Infantry inside terrain?", "Not just behind it"), new("A Command Point left?", "For their turn"),
                new("Best unit safe?", "Count their Move plus 12\""),
            ],
        };
    }

    private static string Job(Unit unit, Unit holder)
    {
        var range = unit.Weapons.Select(w => w.Range).DefaultIfEmpty().Max();

        return unit == holder ? "Take the nearest objective and stay"
            : unit.Has("DEEP STRIKE") ? "May wait in reserve and land from round two"
            : unit.IsBig ? "Stand where it sees much and few can reach it"
            : unit.Has("CHARACTER") ? "Stay with a squad, never alone in front"
            : range <= 12 ? $"Stay hidden until enemies come within {range}\""
            : "Take the second objective";
    }
}
