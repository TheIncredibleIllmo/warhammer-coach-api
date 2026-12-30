using Api.Features.Training.Decks;
using static Api.Features.Lessons.Say;

namespace Api.Features.Lessons.Content;

public static class ShootLesson
{
    public static IEnumerable<Step> Steps(Scene scene)
    {
        var attack = scene.Attack!;
        var (unit, weapon, target) = attack;
        var distance = weapon.Range * 3 / 4;

        yield return new("May this unit shoot?", "It depends on what the unit did in the Movement phase.", "10.02")
        {
            Table =
            [
                new("Stayed, or made a normal move", "Yes", true), new("Advanced", "Only Assault weapons"),
                new("Fell back", "No"), new("Is in combat", "Only Close-Quarters weapons, monsters and vehicles"),
            ],
            Ask = new($"{unit.Name} made a normal move and no enemy is near. May it shoot?", YesNo, Yes, "A normal move costs nothing. Each unit shoots once."),
        };
        yield return new("Is the target allowed?", "Three checks: you can see it, the weapon reaches it, and it is not locked in combat.", "04.02")
        {
            Look = [new(weapon.Name, "Range", $"{weapon.Range}\"", "how far it reaches"), new(target.Name, "Distance", $"{distance}\"", "from your closest model")],
            Ask = new($"You can see the enemy {target.Name}, and it is not in combat. May you shoot it?", YesNo, Yes, $"{distance}\" is within {weapon.Range}\", so all three checks are fine."),
            Tip = "Measure before you choose. You may measure at any time. Monsters and vehicles are an exception: you may shoot them in combat, but it is harder to hit.",
        };
        foreach (var step in AttackSteps.For(attack, scene.Random)) yield return step;
    }
}

public static class ChargeLesson
{
    public static IEnumerable<Step> Steps(Scene scene)
    {
        var (unit, target) = (scene.Fighter, scene.Holder);
        var distance = scene.Random.Next(4, 11);
        var odds = ChargeDeck.Odds(distance);
        var dice = Throw(2, scene.Random);

        yield return new("May this unit charge?", $"{unit.Name} wants to charge an enemy {target.Name}. Check three things first.", "11.02")
        {
            Table = [new("An enemy is within 12\"", "Yes", true), new("It did not advance or fall back", "Yes", true), new("It is not in combat already", "Yes", true)],
            Ask = new($"What if {unit.Name} had advanced this turn?", ["It may still charge", "It may not charge"], "It may not charge", "Advancing costs the charge. Plan this in your Movement phase."),
        };
        yield return new("What must you roll?", "You roll two dice and add them up. The total must cover the whole distance to the target.", "11.04")
        {
            Look = [new(target.Name, "Distance", $"{distance}\"", "between the closest bases")],
            Ask = new("What must the two dice add up to?", [.. Near(distance, distance - 2, distance + 2).Select(n => $"{n} or more")], $"{distance} or more", $"{distance}\" away means {distance} or more."),
        };
        yield return new("Is it worth the risk?", "Two dice make 7 most often. Below that you will usually get there. Above it you will usually fail.", "11.02")
        {
            Table = [.. new[] { 5, 7, 9, 11 }.Append(distance).Distinct().Order().Select(n => new Row($"{n} or more", $"about {ChargeDeck.Odds(n)} of 100", n == distance))],
            Ask = new("Will this charge usually work?", YesNo, odds > 50 ? Yes : No, $"It works about {odds} times out of 100."),
            Tip = odds > 50 ? "Good odds. Think about what happens if it fails anyway." : "Shoot first, or move closer and charge next turn, unless failing costs you nothing.",
        };

        var made = dice.Sum() >= distance;
        yield return new("Roll the charge", "Take both dice.", "11.02")
        {
            Look = [new("You need", "Total", $"{distance}+", "both dice together")],
            Roll = new(You, dice, distance, made ? $"{dice.Sum()}! The charge works." : $"{dice.Sum()}. Too short this time.") { Together = true },
        };
        yield return made
            ? new("You are in combat", "Every model moves closer, and into contact if it can. The unit must end within 2\" of its target, and not within 2\" of any other enemy.", "11.04")
            {
                Ask = new($"What does {unit.Name} gain for charging?", ["It fights first", "More attacks", "Better armour"], "It fights first", "Until the end of the turn it fights before units that did not charge."),
            }
            : new("The charge failed", $"{unit.Name} stays exactly where it is. Nothing is lost, but it may now stand in the open.", "11.02")
            {
                Ask = new("Does the unit move part of the way?", YesNo, No, "A failed charge does not move at all."),
                Tip = "The stratagem Command Re-roll lets you roll both dice again for 1 Command Point.",
            };
    }
}

public static class FightLesson
{
    public static IEnumerable<Step> Steps(Scene scene)
    {
        var attack = scene.Attack!;
        var (unit, weapon, target) = attack;

        yield return new("Pile in", "The phase starts with a small step. First your units in combat, then theirs, may move up to 3\" closer. Models that already touch an enemy stay where they are.", "12.02")
        {
            Ask = new("Why would you pile in?", ["To bring more models into the fight", "To get away"], "To bring more models into the fight", "Only models within 2\" of the enemy can attack. Three inches often adds one or two."),
        };
        yield return new("Who fights first?", "Units that charged fight first. After that, you and your opponent take turns picking one unit each.", "12.04")
        {
            Ask = new($"{unit.Name} charged the enemy {target.Name}. Who fights first?", ["The unit that charged", "The unit that was charged"], "The unit that charged", "That is the reward for charging: you may remove models before they can hit back."),
        };
        yield return new("Choose a weapon", $"Each model fights with one melee weapon. Here they use {weapon.Name}. The rest is the same as shooting: hit, wound, save, damage.", "04.01");
        List<Step> steps = [.. AttackSteps.For(attack, scene.Random)];
        foreach (var step in steps) yield return step;

        yield return steps.Any(s => s.Fallen == target.Models)
            ? new("Nobody hits back", $"Usually whoever is left in the enemy {target.Name} now fights you, with the same steps, even though it is your turn.", "12.04")
            {
                Ask = new($"Who is left in the enemy {target.Name} to hit back?", ["Nobody", "The whole squad"], "Nobody", "You removed every model before it could fight. That is why it pays to charge first."),
            }
            : new("They hit back", $"Whoever is left in the enemy {target.Name} now fights you, with the same steps. It does not matter that it is your turn.", "12.04")
            {
                Ask = new("May your opponent skip this fight?", YesNo, No, "Every unit that is in combat must fight once."),
            };
        yield return new("Consolidate", "When everybody has fought, units may move up to 3\" again: towards an enemy that is close, or onto an objective when no enemy is within 3\".", "12.08")
        {
            Ask = new("The enemy is gone and an objective is 2\" away. What do you do?", ["Step onto it", "Stay"], "Step onto it", "Those free inches win objectives. Beginners often forget them."),
            Tip = "Careful near fresh enemies. If you step into a unit that has not fought yet, it fights you now.",
        };
    }
}
