using Api.Features.Formats;
using static Api.Features.Lessons.Say;

namespace Api.Features.Lessons.Content;

public static class TurnLesson
{
    public static IEnumerable<Step> Steps(Scene scene)
    {
        var (holder, fighter) = (scene.Holder.Name, scene.Fighter.Name);

        yield return new("Five phases, always in this order", $"You play a whole turn, then your opponent does. Together that is one battle round. A 1000-point match has {GameFormat.Incursion.Rounds}.", "07.02")
        {
            Table =
            [
                new("1. Command", "Get a Command Point, test shaken units"), new("2. Movement", "Move each unit once"),
                new("3. Shooting", "Shoot with each unit once"), new("4. Charge", "Run into combat"), new("5. Fight", "Everybody in combat fights"),
            ],
            Tip = "Say the name of each phase out loud when it starts. Your opponent will help you if you forget something.",
        };
        yield return new("1. Command phase", "A short phase. You collect a Command Point, the money for special tricks. Units that lost half their models test their nerve.", "08.02")
        {
            Ask = new("Who gets a Command Point in your Command phase?", ["Only you", "Both of you", "Only your opponent"], "Both of you", "Both players get one in every Command phase, yours and theirs."),
        };
        yield return new("2. Movement phase", "Pick a unit, move it, then pick the next. This phase wins matches, because objectives are won by standing on them.", "09.02")
        {
            Ask = new($"You moved {holder} and started shooting. You forgot {fighter}. May it still move?", YesNo, No, "The phases do not go back. Look over all your units before you leave a phase."),
        };
        yield return new("3. Shooting phase", "Pick a unit, choose a target, resolve all its shots, then pick the next. Units that made a normal move can shoot as usual.", "10.02")
        {
            Ask = new($"{holder} has shot. May it shoot again this phase?", YesNo, No, "Each unit shoots once in your Shooting phase."),
        };
        yield return new("4. Charge phase", "A charge is a dash into combat. You need an enemy within 12\", and then two dice must cover the distance.", "11.02")
        {
            Ask = new($"The nearest enemy is 13\" from {fighter}. May it charge?", YesNo, No, "It is more than 12\" away, so you cannot even try."),
        };
        yield return new("5. Fight phase", "Every unit that is in combat fights, no matter whose turn it is. Then your turn ends.", "12.04")
        {
            Ask = new("It is your turn. Do enemy units in combat fight too?", YesNo, Yes, "Both sides fight in every Fight phase. Only charge when you can live with the answer."),
        };
    }
}
