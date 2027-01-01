using Api.Features.Armies;
using Api.Features.Training.Decks;

namespace Api.Features.Lessons;

/// <summary>Every die of one attack, in the order they are rolled.</summary>
public sealed record AttackRoll(IReadOnlyList<int> Hit, IReadOnlyList<int> Wound, IReadOnlyList<int> Save)
{
    /// <summary>Failed wound dice of a twin-linked weapon, rolled again.</summary>
    public IReadOnlyList<int> WoundAgain { get; init; } = [];

    public int Hits { get; init; }

    /// <summary>Hits that wounded by themselves (Lethal Hits). They are part of <see cref="Hits"/> and <see cref="Wounds"/>, and have no wound die.</summary>
    public int Lethal { get; init; }

    /// <summary>Wounds that skipped the save (Devastating Wounds). They are part of <see cref="Wounds"/> and <see cref="Through"/>, and have no save die.</summary>
    public int Critical { get; init; }

    public int Wounds { get; init; }

    /// <summary>Wounds the armour did not stop.</summary>
    public int Through { get; init; }

    /// <summary>What each of them takes off, in order: the normal ones first, then the critical ones. A printed number is repeated, a rolled one is different each time.</summary>
    public IReadOnlyList<int> Damage { get; init; } = [];

    /// <summary>The dice behind <see cref="Damage"/>. Empty when the number is printed.</summary>
    public IReadOnlyList<int> DamageDice { get; init; } = [];
}

/// <summary>One weapon profile of one unit against one other unit. No cover and no special abilities of units.</summary>
public sealed record Attack(Unit Attacker, Weapon Weapon, Unit Target)
{
    public string TargetId { get; init; } = Target.Id;

    /// <summary>What the first model still has, when it was hurt before. Null when it has all its wounds.</summary>
    public int? FirstModel { get; init; }

    /// <summary>The dice that decided how many attacks there are, for all weapons. Null before they are rolled, and when nothing has to be rolled.</summary>
    public IReadOnlyList<int>? Rolled { get; init; }

    /// <summary>Rolls for the number of attacks, once for each weapon. The same attack when the number is printed.</summary>
    public Attack RollAttacks(Random random) =>
        Weapon.RolledAttacks is { } printed && RolledNumber.Parse(printed) is { } number
            ? this with { Rolled = [.. Enumerable.Range(0, Weapon.Count).SelectMany(_ => number.Throw(random))] }
            : this;

    /// <summary>Blast adds dice for every five models in the target, for each weapon.</summary>
    public int Dice => Rolled is { } rolled && RolledNumber.Parse(Weapon.RolledAttacks) is { } number
        ? rolled.Sum() + Weapon.Count * (number.Plus + Weapon.Blast * (Target.Models / 5))
        : Weapon.Count * (Weapon.Attacks + Weapon.Blast * (Target.Models / 5));

    /// <summary>Null when the weapon hits by itself.</summary>
    public int? HitNeeded => Weapon.Torrent ? null : Weapon.Skill;

    public int WoundNeeded => WoundDeck.Needed(Weapon.Strength, Target.Stats.Toughness);

    /// <summary>Null when nothing can save the model.</summary>
    public int? SaveNeeded => SaveDeck.Needed(new(Target.Stats.Save, Weapon.Ap, Target.Stats.Invulnerable));

    /// <summary>
    /// Takes the damage off, one model after the other. Damage left over when a model falls is lost.
    /// Left is what the next model still has: all its wounds when it is not hurt, 0 when nobody is left.
    /// </summary>
    public (int Fallen, int Left) Take(IReadOnlyList<int> damage)
    {
        var fallen = 0;
        var left = FirstModel ?? Target.Stats.Wounds;
        foreach (var hit in damage)
        {
            if (fallen == Target.Models) break;
            left -= hit;
            if (left <= 0)
            {
                fallen++;
                left = Target.Stats.Wounds;
            }
        }
        return (fallen, fallen == Target.Models ? 0 : left);
    }

    /// <summary>The expected number of wounds that get through, before anything is rolled, rounded to 1 decimal.</summary>
    public double Average()
    {
        var attacks = RolledNumber.Parse(Weapon.RolledAttacks)?.Average ?? Weapon.Attacks;
        var dice = Weapon.Count * (attacks + Weapon.Blast * (Target.Models / 5));
        return Math.Round(dice * Odds.Through(Weapon, Target.Stats), 1);
    }

    /// <summary>
    /// An example for the lesson: rolled again until something gets through, so the player sees every step.
    /// Weak attacks may still fail, and then the lesson stops where the attack stops.
    /// </summary>
    public AttackRoll Example(Random random)
    {
        var roll = Roll(random);
        for (var tries = 1; roll.Through == 0 && tries < 200; tries++) roll = Roll(random);
        return roll;
    }

    /// <summary>Only hits roll to wound, and only wounds roll to save.</summary>
    public AttackRoll Roll(Random random)
    {
        var hit = HitNeeded is null ? [] : Say.Throw(Dice, random);
        var hits = HitNeeded is { } needed ? hit.Count(d => d >= needed) + hit.Count(d => d == 6) * Weapon.SustainedHits : Dice;

        var lethal = Weapon.Lethal ? hit.Count(d => d == 6) : 0;
        var wound = Say.Throw(hits - lethal, random);
        var failed = wound.Count(d => d < WoundNeeded);
        var again = Weapon.TwinLinked ? Say.Throw(failed, random) : [];
        var wounds = hits - failed + again.Count(d => d >= WoundNeeded);
        var critical = Weapon.Devastating ? wound.Count(d => d == 6) + again.Count(d => d == 6) : 0;

        var save = SaveNeeded is null ? [] : Say.Throw(wounds - critical, random);
        var through = SaveNeeded is { } armour ? save.Count(d => d < armour) + critical : wounds;

        var (damage, damageDice) = Weapon.RolledDamage is { } printed && RolledNumber.Parse(printed) is { } number
            ? RollDamage(through, number, random)
            : (Enumerable.Repeat(Weapon.Damage, through).ToList(), []);

        return new AttackRoll(hit, wound, save)
        {
            WoundAgain = again,
            Hits = hits,
            Lethal = lethal,
            Critical = critical,
            Wounds = wounds,
            Through = through,
            Damage = damage,
            DamageDice = damageDice,
        };
    }

    private static (IReadOnlyList<int> Damage, IReadOnlyList<int> Dice) RollDamage(int through, RolledNumber number, Random random)
    {
        List<int> damage = [];
        List<int> dice = [];
        for (var i = 0; i < through; i++)
        {
            var thrown = number.Throw(random);
            dice.AddRange(thrown);
            damage.Add(thrown.Sum() + number.Plus);
        }
        return (damage, dice);
    }

}
