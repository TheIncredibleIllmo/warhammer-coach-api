using Api.Features.Armies;
using Api.Features.Training.Decks;

namespace Api.Features.Lessons;

/// <summary>Every die of one attack, in the order they are rolled.</summary>
public sealed record AttackRoll(IReadOnlyList<int> Hit, IReadOnlyList<int> Wound, IReadOnlyList<int> Save)
{
    /// <summary>Failed wound dice of a twin-linked weapon, rolled again.</summary>
    public IReadOnlyList<int> WoundAgain { get; init; } = [];

    public int Hits { get; init; }

    public int Wounds { get; init; }

    /// <summary>Wounds the armour did not stop.</summary>
    public int Through { get; init; }
}

/// <summary>One weapon profile of one unit against one other unit. No cover and no special abilities of units.</summary>
public sealed record Attack(Unit Attacker, Weapon Weapon, Unit Target)
{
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

    /// <summary>How many wounds must get through to remove one model.</summary>
    public int ThroughPerModel => (int)Math.Ceiling(Target.Stats.Wounds / (double)Weapon.Damage);

    /// <summary>Damage that is left over when a model falls is lost, so whole models are counted.</summary>
    public int Fallen(int through) => Math.Min(Target.Models, through / ThroughPerModel);

    /// <summary>The expected number of wounds that get through, before anything is rolled, rounded to 1 decimal.</summary>
    public double Average()
    {
        var hits = HitNeeded is { } hit ? Chance(hit) + Weapon.SustainedHits / 6.0 : 1;
        var wound = Chance(WoundNeeded);
        if (Weapon.TwinLinked) wound += (1 - wound) * wound;
        var unsaved = SaveNeeded is { } save ? 1 - Chance(save) : 1;
        var attacks = RolledNumber.Parse(Weapon.RolledAttacks)?.Average ?? Weapon.Attacks;
        var dice = Weapon.Count * (attacks + Weapon.Blast * (Target.Models / 5));
        return Math.Round(dice * hits * wound * unsaved, 1);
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

        var wound = Say.Throw(hits, random);
        var failed = wound.Count(d => d < WoundNeeded);
        var again = Weapon.TwinLinked ? Say.Throw(failed, random) : [];
        var wounds = hits - failed + again.Count(d => d >= WoundNeeded);

        var save = SaveNeeded is null ? [] : Say.Throw(wounds, random);
        var through = SaveNeeded is { } armour ? save.Count(d => d < armour) : wounds;

        return new AttackRoll(hit, wound, save) { WoundAgain = again, Hits = hits, Wounds = wounds, Through = through };
    }

    private static double Chance(int needed) => (7 - needed) / 6.0;
}
