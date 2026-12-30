using Api.Features.Formats;
using static Api.Features.Lessons.Say;

namespace Api.Features.Lessons.Content;

/// <summary>What happens before the first turn. From the mission deck, not from the rulebook.</summary>
public static class SetupLesson
{
    private const string Source = "Mission deck";

    public static IEnumerable<Step> Steps(Scene scene)
    {
        var size = GameFormat.Incursion;
        var half = size.Points / 2;

        yield return new("What you play for", $"The player with the most Victory Points (VP) wins after {size.Rounds} rounds. Points come from missions. Removing models only pays when your mission says so.", Source)
        {
            Table = [new("Main mission", "up to 45"), new("Secondary missions", "up to 45"), new("Painted army", "10")],
            Ask = new("You removed more models, your opponent has more VP. Who wins?", [You, Opponent], Opponent, "Only the points count. That is why this app talks so much about objectives."),
            Tip = "In your first matches, leave out the secondary missions. The deck itself suggests this for new players.",
        };
        yield return new("Find your mission", "Both players show a Force Disposition card. It says what kind of battle your army wants. On your own card, look for the symbol of your opponent: that is your main mission.", Source)
        {
            Ask = new("Do both players always have the same main mission?", YesNo, No, "Each reads their own card. You only share a mission when both cards are the same."),
        };
        yield return new("Set up the table", "Draw a Deployment card. It shows where the objectives lie and where each army may start. Every objective lies on a piece of terrain.", Source)
        {
            Look = [new("Your table", "Size", "44\" × 60\"", "about a dining table")],
            Tip = "Use a ready-made layout from the official app. It saves half an hour and it is fair.",
        };
        yield return new("Attacker and defender", "Both players roll a die. The winner decides who is the attacker and who is the defender. This does not decide who takes the first turn.", Source)
        {
            Ask = new("You are the attacker. Do you take the first turn?", ["Always", "We do not know yet"], "We do not know yet", "The first turn is another roll, after both armies are on the table."),
        };
        yield return new("Who waits?", "Now you write down in secret which units start inside a transport, and which wait in reserve. Reserves arrive later, from round two.", "20.01")
        {
            Look = [new("Your army", "Limit", $"{size.Points}", "points in this match")],
            Ask = new("Reserves may cost half of the limit at most. How many points is that?", Near(half, half / 2, size.Points), $"{half}", $"Half of {size.Points} is {half}. A unit that has not arrived by the end of round three is lost."),
        };
        yield return new("Put down your units", "Take turns and place one unit at a time inside your own zone. The defender starts.", Source)
        {
            Ask = new("What does the coach put down first?", ["Units whose place is clear", "The best unit"], "Units whose place is clear", "Your opponent reacts to what they see. Keep them guessing about your best unit."),
            Tip = "Place your squads behind or inside terrain. You do not know yet who shoots first.",
        };
        yield return new("Who starts?", "Both players roll a die, and the winner takes the first turn. That player goes first in every round.", Source)
        {
            Ask = new("Your army is on the table. What should you be ready for?", ["To shoot first", "To be shot at first", "Both"], "Both", "It is an even roll, so hide what must not die, and still have a plan for going first."),
        };
    }
}
