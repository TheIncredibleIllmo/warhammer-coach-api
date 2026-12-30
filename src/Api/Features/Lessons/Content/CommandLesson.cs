using System.Globalization;
using static Api.Features.Lessons.Say;

namespace Api.Features.Lessons.Content;

public static class CommandLesson
{
    public static IEnumerable<Step> Steps(Scene scene)
    {
        var unit = scene.Holder;
        var (full, things) = unit.Models > 1 ? (unit.Models, "models") : (unit.Stats.Wounds, "wounds");
        var left = full / 2;
        var nerve = unit.Stats.Leadership;
        var dice = Throw(2, scene.Random);
        var brave = dice.Sum() >= nerve;

        yield return new("Take your Command Point", "Both players gain one Command Point (CP). It happens in your Command phase and again in your opponent's.", "08.02")
        {
            Table = [new("Your Command phase", "+1 for you, +1 for them"), new("Their Command phase", "+1 for you, +1 for them")],
            Ask = new("How many do you gain in a whole battle round?", Near(2, 1, 3), "2", "One in your Command phase and one in theirs."),
            Tip = "Keep a die beside the table that shows your points.",
        };
        yield return new("Who must test its nerve?", "Units that are down to half of their models, or fewer. A single model, such as a tank, tests when it is down to half of its wounds. Units that are still shaken test again.", "08.03")
        {
            Look = [new(unit.Name, "Started with", $"{full}", things), new(unit.Name, "Left", $"{left}", things)],
            Ask = new($"Must {unit.Name} test?", YesNo, Yes, string.Create(CultureInfo.InvariantCulture, $"Half of {full} is {full / 2.0:0.#}, and {left} is not more than that.")),
        };
        yield return new("The test", "Roll two dice and add them up. Reach the unit's Leadership (LD) and it stays calm. This is called a battle-shock roll.", "01.07")
        {
            Look = [new(unit.Name, "LD", $"{nerve}+", "the total you need")],
            Ask = new("What must the two dice add up to?", [.. Near(nerve, nerve - 2, nerve + 2).Select(n => $"{n} or more")], $"{nerve} or more", $"LD {nerve}+ means {nerve} or more, for both dice together."),
            Roll = new(You, dice, nerve, brave ? $"{dice.Sum()}. {unit.Name} stays calm." : $"{dice.Sum()}. {unit.Name} is battle-shocked.") { Together = true },
        };
        yield return new("What if it fails?", "The unit stays on the table and can still move, shoot and fight. But it is battle-shocked, and that costs you three things.", "01.07")
        {
            Table =
            [
                new("Objectives", "Its models count for nothing"), new("Stratagems", "You cannot use one on it"), new("Actions", "It cannot start or finish a mission task"),
            ],
            Ask = new("Your battle-shocked unit stands alone on an objective. Do you control it?", YesNo, No, "It counts for zero, and zero controls nothing. Send another unit to help."),
            Tip = "It tests again in your next Command phase. Pass, and it is back to normal. If it must leave combat before that, every model rolls a die, and each 1 or 2 hurts the unit.",
        };
    }
}
