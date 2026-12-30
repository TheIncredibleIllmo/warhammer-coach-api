using static Api.Features.Lessons.Say;

namespace Api.Features.Lessons.Content;

public static class UnitLesson
{
    public static IEnumerable<Step> Steps(Scene scene)
    {
        var unit = scene.Holder;
        var (name, stats) = (unit.Name, unit.Stats);
        var weapon = unit.Weapons.MaxBy(w => w.Range)!;

        yield return new("This is your unit", $"{name} is one unit of {Count(unit.Models, "model")}. They move, shoot and fight together. Its datasheet has a row of numbers. We take them one by one.", "01.02")
        {
            Table =
            [
                new("M", "How far it moves"), new("T", "How hard it is to hurt"), new("SV", "Its armour"),
                new("W", "What one model can take"), new("LD", "Its nerve"), new("OC", "How much it counts on an objective"),
            ],
        };
        yield return new("M: Move", "How far each model may walk in a normal move, in inches. Measure from the base.", "09.05")
        {
            Look = [new(name, "M", $"{stats.Move}\"", "inches for each model")],
            Ask = new("How far may each model go?", [.. Near(stats.Move, stats.Move - 2, stats.Move * 2).Select(n => $"{n}\"")], $"{stats.Move}\"", $"The number after M is the distance: {stats.Move}\"."),
        };
        yield return new("W: Wounds", "How much damage one model can take before you remove it. Damage stays on the model.", "05.04")
        {
            Look = [new(name, "W", $"{stats.Wounds}", "for each model")],
            Ask = new("One model takes 1 damage. Do you remove it?", YesNo, stats.Wounds == 1 ? Yes : No,
                stats.Wounds == 1 ? "It had only 1 wound, so it is gone." : $"It had {stats.Wounds}, so it stays with {stats.Wounds - 1} left. Put a die beside it to remember."),
        };
        yield return new("SV: Save", "The die roll that stops a wound. A plus means \"or more\". So a LOWER number is better, because more dice reach it.", "05.04")
        {
            Look = [new(name, "SV", $"{stats.Save}+", $"a {stats.Save} or more stops the wound")],
            Ask = new("Which armour is better?", ["2+", "5+"], "2+", "2+ works on five of the six sides of a die. 5+ works on only two."),
        };
        yield return new("OC: Objective Control", "How much each model counts when you stand on an objective. Add up all the models that are there.", "14.02")
        {
            Look = [new(name, "OC", $"{stats.Control}", "for each model"), new(name, "Models", $"{unit.Models}", "in the unit")],
            Ask = new("The whole unit stands on an objective. What does it count for?", Near(unit.Control, stats.Control, unit.Models, unit.Control + 2), $"{unit.Control}",
                $"{unit.Models} × {stats.Control} = {unit.Control}. The side with more takes the objective."),
        };
        yield return new("A weapon line", $"Weapons have their own row. This is the {weapon.Name}. You read it from left to right while you attack.", "04.03")
        {
            Look =
            [
                new(weapon.Name, "Range", weapon.Melee ? "Melee" : $"{weapon.Range}\"", "how far it reaches"),
                new(weapon.Name, "A", $"{weapon.Attacks}", "how many dice"),
                new(weapon.Name, weapon.Melee ? "WS" : "BS", weapon.Torrent ? "-" : $"{weapon.Skill}+", "what you need to hit"),
                new(weapon.Name, "S", $"{weapon.Strength}", "compared with their T, to wound"),
                new(weapon.Name, "AP", Ap(weapon.Ap), "makes their armour worse"),
                new(weapon.Name, "D", $"{weapon.Damage}", "damage for each wound that gets through"),
            ],
            Ask = new("Which number do you compare with the enemy's Toughness?", ["A", "S", "AP"], "S", "Strength against Toughness tells you what you need to wound. You will do it in the shooting lesson."),
        };
    }
}
