using Api.Features.Stratagems;
using static Api.Features.Lessons.Say;

namespace Api.Features.Lessons.Content;

public static class StratagemLesson
{
    private const int ExplosiveDice = 6;
    private const int ExplosiveTarget = 4;

    public static IEnumerable<Step> Steps(Scene scene)
    {
        var dice = Throw(ExplosiveDice, scene.Random);
        var good = dice.Count(d => d >= ExplosiveTarget);
        var throwers = scene.Army.With("EXPLOSIVES", "GRENADES");
        var smokers = scene.Army.With("SMOKE");
        var expensive = Stratagem.All.MaxBy(s => s.Cost)!;

        yield return new("A trick you pay for", "A stratagem is a special trick. You pay with Command Points (CP), and each one says when you may use it. You have ten that every army knows. Start with three.", "15.01")
        {
            Table = [.. Stratagem.All.Where(s => s.Level == 1).Select(s => new Row(s.Name, s.Does))],
            Ask = new($"You have 1 CP. {expensive.Name} costs {expensive.Cost}. Can you use it?", YesNo, No, "No credit here. Without enough points you cannot use it."),
        };
        yield return new("Three limits", "Remember these and nobody will stop you at the table.", "15.01")
        {
            Table =
            [
                new("The same stratagem", "Once in a phase"), new("One unit", "One stratagem in a phase"), new("A battle-shocked unit", "None at all"),
            ],
            Ask = new("You used Command Re-roll in your Shooting phase. May you use it again in your Charge phase?", YesNo, Yes, "The limit is once in each phase, and the Charge phase is a new one."),
        };
        yield return new("1. Command Re-roll", "Did a roll go wrong? Pay 1 CP and roll that die again. For a charge you roll both dice again. It works in both turns.", "15.02")
        {
            Ask = new("Which roll does the coach save it for?", ["A charge that must work", "The first miss of the game"], "A charge that must work", "You get about two points in a round. Spend them where one die changes the battle."),
            Tip = "It does not work for battle-shock. The third stratagem of this lesson does.",
        };
        yield return new("2. Explosives", "Throw six dice at an enemy you can see within 8\". Each 4 or more is a mortal wound: 1 damage that no armour can stop.", "15.05")
        {
            Look = [new("Your units", "Can throw", $"{throwers.Count}", throwers.Count == 0 ? "none in this army" : string.Join(", ", throwers.Select(u => u.Name)))],
            Ask = new("Which target is worth it?", ["A tank with great armour", "A weak squad in the open"], "A tank with great armour", "Armour does not help against mortal wounds, so use them where your guns fail."),
            Roll = new(You, dice, ExplosiveTarget, $"{Count(good, "mortal wound")} for 1 CP. Three is normal."),
            Tip = "Not after an advance, and not from combat or into combat.",
        };
        yield return new("3. Insane Bravery", "A unit must test its nerve, and an objective depends on it? Pay 1 CP before you roll, and it passes.", "15.04")
        {
            Table = [new("When", "Before the roll"), new("How often", "Once in the whole battle"), new("Already battle-shocked", "Too late")],
            Ask = new("You rolled and failed. May you use it now?", YesNo, No, "It comes before the roll. Decide first, then roll."),
        };
        yield return new("In their turn", "You get a point in their Command phase too, because tricks also work in their turn. Learn these next.", "15.10")
        {
            Table = [.. Stratagem.All.Where(s => s.Level == 2).Select(s => new Row(s.Name, s.Does))],
            Look = [new("Your units", "Have smoke", $"{smokers.Count}", smokers.Count == 0 ? "none in this army" : string.Join(", ", smokers.Select(u => u.Name)))],
            Tip = "Keep one point for their turn. The Stratagems page shows all of them, with the units that can use them.",
        };
    }
}
