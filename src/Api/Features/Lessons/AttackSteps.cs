using Api.Features.Armies;
using Api.Features.Training.Decks;
using static Api.Features.Lessons.Say;

namespace Api.Features.Lessons;

/// <summary>Takes the player through one attack, one roll at a time.</summary>
public static class AttackSteps
{
    public static IEnumerable<Step> For(Attack attack, Random random)
    {
        var roll = attack.Example(random);

        yield return CountDice(attack);
        yield return Hit(attack, roll);
        if (roll.Hits == 0)
        {
            yield return Stop("No hits, so nobody rolls to wound. That is normal with few dice.", "05.01");
            yield break;
        }

        yield return Wound(attack, roll);
        if (roll.Wounds == 0)
        {
            yield return Stop($"{Count(roll.Hits, "hit")}, but nothing hurt the target. There is nothing to save, so the attack is over.", "05.02");
            yield break;
        }

        yield return Save(attack, roll);
        if (roll.Through == 0)
        {
            yield return Stop("Every wound was saved. Good armour does that. A weapon with better AP would help here.", "05.04");
            yield break;
        }

        yield return Damage(attack, roll);
        yield return Recap(attack, roll);
    }

    private static Step CountDice(Attack attack)
    {
        var (attacker, weapon, target) = attack;
        var blast = weapon.Blast * (target.Models / 5);
        List<Look> look =
        [
            new(attacker.Name, "Weapons", $"{weapon.Count}", $"{weapon.Name}, in the whole unit"),
            new(weapon.Name, "Attacks (A)", $"{weapon.Attacks}", "dice for each weapon"),
        ];
        if (weapon.Blast > 0) look.Add(new(weapon.Name, "Blast", $"{weapon.Blast}", "more dice per weapon for every 5 models in the target"));

        var sum = blast > 0 ? $"{weapon.Count} × ({weapon.Attacks} + {blast} for Blast)" : $"{weapon.Count} × {weapon.Attacks}";

        return new Step("Count your dice", $"One die is one attack. Multiply the number of weapons by their Attacks.{(weapon.Melee ? " Here every model is close enough to fight." : "")}", "04.03")
        {
            Look = look,
            Ask = new("How many dice do you roll?",
                Near(attack.Dice, weapon.Count, weapon.Count + weapon.Attacks, attack.Dice + weapon.Count), $"{attack.Dice}", $"{sum} = {attack.Dice} dice."),
            Tip = weapon.RapidFire > 0 ? $"Rapid Fire gives {weapon.RapidFire} more per weapon within half range. This target is farther away than that." : null,
        };
    }

    private static Step Hit(Attack attack, AttackRoll roll)
    {
        var weapon = attack.Weapon;
        if (attack.HitNeeded is not { } needed)
        {
            return new Step("Roll 1 of 3: to hit", $"{weapon.Name} has [TORRENT]. It fills the area, so nobody aims: all {attack.Dice} attacks hit. Skip this roll.", "24.37")
            {
                Look = [new(weapon.Name, "Skill", "none", "no roll to hit")],
            };
        }

        var skill = weapon.Melee ? "Weapon Skill (WS)" : "Ballistic Skill (BS)";
        var sixes = roll.Hit.Count(d => d == 6);
        var extra = weapon.SustainedHits > 0 && sixes > 0 ? $" Each 6 adds {weapon.SustainedHits} more, because of Sustained Hits." : "";

        return new Step("Roll 1 of 3: to hit", $"Do you hit at all? Look at the {skill} of your weapon. Every die that shows this number or more is a hit.", "05.01")
        {
            Look = [new(weapon.Name, skill, $"{needed}+", "the lowest die that hits")],
            Ask = new("Which dice hit?", Dice.Targets, $"{needed}+",
                $"The {skill} is {needed}+, so {needed} or more hits. A 1 always misses and a 6 always hits."),
            Roll = new(You, roll.Hit, needed, $"{Count(roll.Hits, "hit")}.{extra} The dice that missed are out."),
        };
    }

    private static Step Wound(Attack attack, AttackRoll roll)
    {
        var (strength, toughness, needed) = (attack.Weapon.Strength, attack.Target.Stats.Toughness, attack.WoundNeeded);

        return new Step("Roll 2 of 3: to wound", $"You hit. But does it hurt? Roll your {Count(roll.Hits, "hit")} again and compare Strength with Toughness.", "05.02")
        {
            Look =
            [
                new(attack.Weapon.Name, "Strength (S)", $"{strength}", "how hard it hits"),
                new(attack.Target.Name, "Toughness (T)", $"{toughness}", "how hard it is to hurt"),
            ],
            Table =
            [
                new("S is double T, or more", "2+", needed == 2),
                new("S is higher than T", "3+", needed == 3),
                new("S and T are equal", "4+", needed == 4),
                new("S is lower than T", "5+", needed == 5),
                new("S is half of T, or less", "6+", needed == 6),
            ],
            Ask = new($"S {strength} against T {toughness}. What do you need?", Dice.Targets, $"{needed}+", Compare(strength, toughness)),
            Roll = new(You, roll.Wound, needed, $"{Count(roll.Wounds, "wound")}. {(attack.Weapon.TwinLinked ? "Twin-linked let you roll the failed dice again. " : "")}Now your opponent gets a chance to stop them.")
            {
                Again = roll.WoundAgain,
            },
        };
    }

    private static string Compare(int strength, int toughness)
    {
        var needed = WoundDeck.Needed(strength, toughness);
        var words = needed switch
        {
            2 => $"{strength} is at least double {toughness}",
            3 => $"{strength} is higher than {toughness}, but not double",
            4 => "They are equal",
            5 => $"{strength} is lower than {toughness}, but more than half",
            _ => $"{strength} is half of {toughness}, or less",
        };
        return $"{words}, so you need {needed}+.";
    }

    private static Step Save(Attack attack, AttackRoll roll)
    {
        var (stats, ap) = (attack.Target.Stats, attack.Weapon.Ap);
        var armour = stats.Save + ap;
        List<Look> look =
        [
            new(attack.Target.Name, "Save (SV)", $"{stats.Save}+", "their armour"),
            new(attack.Weapon.Name, "AP", Ap(ap), ap == 0 ? "does not weaken armour" : "makes the armour that much worse"),
        ];
        if (stats.Invulnerable is { } ward) look.Add(new(attack.Target.Name, "Invulnerable", $"{ward}+", "a second save that ignores AP"));

        var worn = armour > 6 ? $"AP {Ap(ap)} turns the {stats.Save}+ armour into {armour}+, which no die can reach." : $"Armour {stats.Save}+ with AP {Ap(ap)} needs {armour}+.";
        var better = stats.Invulnerable is { } other ? $" The invulnerable save stays {other}+. They use the better one." : "";
        var answer = attack.SaveNeeded is { } needed ? $"{needed}+" : Dice.NoSave;

        var step = new Step("Roll 3 of 3: the save", $"The dice change hands. Your opponent rolls one die for each of your {Count(roll.Wounds, "wound")} and tries to stop it.", "05.04")
        {
            Look = look,
            Ask = new("What does your opponent need?", Dice.SaveTargets, answer, worn + better),
        };

        return attack.SaveNeeded is { } target
            ? step with { Roll = new(Opponent, roll.Save, target, $"{Count(roll.Wounds - roll.Through, "wound")} stopped, {roll.Through} got through.") }
            : step with { Tip = $"No roll this time: all {roll.Wounds} get through." };
    }

    private static Step Damage(Attack attack, AttackRoll roll)
    {
        var (damage, wounds, target) = (attack.Weapon.Damage, attack.Target.Stats.Wounds, attack.Target);
        var fallen = attack.Fallen(roll.Through);
        var each = attack.ThroughPerModel;
        var left = roll.Through - fallen * each;
        var hurt = left > 0 && fallen < target.Models ? $" One more is hurt and has {wounds - left * damage} left." : "";

        return new Step("Take off the damage", "Each wound that got through does its Damage to one model. Finish that model before you start on the next. Damage left over from a hit is lost.", "05.04")
        {
            Look =
            [
                new("This attack", "Got through", $"{roll.Through}", "wounds that were not saved"),
                new(attack.Weapon.Name, "Damage (D)", $"{damage}", "taken off for each one"),
                new(target.Name, "Wounds (W)", $"{wounds}", "what one model can take"),
            ],
            Ask = new($"How many of the {Count(target.Models, "model")} fall?", Near(fallen, fallen - 1, Math.Min(fallen + 1, target.Models), Math.Min(roll.Through, target.Models)), $"{fallen}",
                $"One model has {wounds} W, so it takes {Count(each, "wound")} of {damage} damage to remove it. {Count(fallen, "model")} fall{(fallen == 1 ? "s" : "")}.{hurt}"),
            Fallen = fallen,
        };
    }

    private static Step Recap(Attack attack, AttackRoll roll) =>
        new("The whole attack", $"This is always the order: hit, wound, save, damage. On average {attack.Average()} get through here. This example has {roll.Through}. Cover and the special abilities of units are left out here.", "05.01")
        {
            Fallen = attack.Fallen(roll.Through),
            Table =
            [
                new("Dice", $"{attack.Dice}"),
                new("Hits", $"{roll.Hits}"),
                new("Wounds", $"{roll.Wounds}"),
                new("Got through the save", $"{roll.Through}"),
                new("Models removed", $"{attack.Fallen(roll.Through)}", Applies: true),
            ],
            Tip = attack.Average() < 1
                ? "This weapon is a poor match for that target. Look for more Strength or better AP."
                : "Dice disappear at every step, and in a real match an attack may stop at any of them. Bring many dice, or a few very strong ones.",
        };

    private static Step Stop(string text, string rule) => new("The attack stops here", text, rule);
}
