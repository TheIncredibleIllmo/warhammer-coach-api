using Api.Features.Training.Decks;

namespace Api.Features.Armies;

/// <summary>What one weapon profile usually does to a target in one turn, worked out from the chance of every result.</summary>
public static class UsualDamage
{
    /// <summary>
    /// The largest number that goes in at least half of all cases: models of a squad, or wounds when the target is one model.
    /// Counts all the weapons of the profile together.
    /// </summary>
    public static int Removed(Weapon weapon, UnitGuide.Target target)
    {
        if (!UnitGuide.Readable(weapon) || UnitGuide.Against(weapon, target) is not { } effective || target.Wounds <= 0)
            return 0;

        var attacks = Outcomes(weapon.RolledAttacks, weapon.Attacks, weapon.Blast * (target.Models / 5));
        var damage = Outcomes(weapon.RolledDamage, weapon.Damage);
        var hits = HitsThrough(effective, target.Stats);
        var perHit = DamageTransitions(damage, target);
        var perDie = perHit.Select((_, lost) => AfterRoll(At(lost, perHit.Length), hits, perHit)).ToArray();

        var wounds = At(0, perDie.Length);
        for (var copy = 0; copy < Math.Max(1, weapon.Count); copy++)
            wounds = AfterRoll(wounds, attacks, perDie);

        var usual = UsualWounds(wounds);
        return target.Models == 1 ? usual : usual / target.Stats.Wounds;
    }

    private static double[] Outcomes(string? rolled, int value, int extra = 0)
    {
        if (RolledNumber.Parse(rolled) is not { } number)
            return At(value + extra, value + extra + 1);

        var outcomes = number.Outcomes;
        var chances = new double[outcomes.Keys.Max() + extra + 1];
        foreach (var (result, chance) in outcomes)
            chances[result + extra] = chance;
        return chances;
    }

    private static double[] HitsThrough(Weapon weapon, Stats target)
    {
        var save = SaveDeck.Needed(new(target.Save, weapon.Ap, target.Invulnerable));
        var unsaved = save is { } needed ? (needed - 1) / 6.0 : 1;
        var wound = (7 - WoundDeck.Needed(weapon.Strength, target.Toughness)) / 6.0;
        var reroll = weapon.TwinLinked ? 1 - wound : 0;
        var devastating = weapon.Devastating ? (1 + reroll) / 6 : 0;
        var through = (wound + reroll * wound - devastating) * unsaved + devastating;
        if (weapon.Torrent) return [1 - through, through];

        // Start with the chance of a critical hit and add its wound or save rolls one at a time.
        var hits = new double[weapon.SustainedHits + 2];
        hits[0] = 1 / 6.0;
        for (var hit = 0; hit <= weapon.SustainedHits; hit++)
        {
            var chance = hit == 0 && weapon.Lethal ? unsaved : through;
            for (var passed = hit + 1; passed > 0; passed--)
                hits[passed] = hits[passed] * (1 - chance) + hits[passed - 1] * chance;
            hits[0] *= 1 - chance;
        }

        var normalHit = (6 - weapon.Skill) / 6.0;
        hits[0] += (weapon.Skill - 1) / 6.0 + normalHit * (1 - through);
        hits[1] += normalHit * through;
        return hits;
    }

    private static double[][] DamageTransitions(double[] damage, UnitGuide.Target target)
    {
        var transitions = new double[target.Wounds + 1][];
        for (var lost = 0; lost < target.Wounds; lost++)
        {
            var next = new double[transitions.Length];
            // Any wounds beyond the current model's remaining wounds are lost.
            var remaining = target.Stats.Wounds - lost % target.Stats.Wounds;
            for (var amount = 0; amount < damage.Length; amount++)
                next[lost + Math.Min(amount, remaining)] += damage[amount];
            transitions[lost] = next;
        }
        transitions[^1] = At(target.Wounds, transitions.Length);
        return transitions;
    }

    private static double[] AfterRoll(double[] wounds, double[] counts, double[][] transitions)
    {
        var result = new double[wounds.Length];
        for (var count = 0; count < counts.Length; count++)
        {
            if (counts[count] > 0)
                for (var lost = 0; lost < wounds.Length; lost++)
                    result[lost] += counts[count] * wounds[lost];

            if (count + 1 < counts.Length)
                wounds = AfterStep(wounds, transitions);
        }
        return result;
    }

    private static double[] AfterStep(double[] wounds, double[][] transitions)
    {
        var next = new double[wounds.Length];
        for (var lost = 0; lost < wounds.Length; lost++)
        {
            if (wounds[lost] == 0) continue;
            for (var total = lost; total < next.Length; total++)
                next[total] += wounds[lost] * transitions[lost][total];
        }
        return next;
    }

    private static double[] At(int outcome, int length)
    {
        var chances = new double[length];
        chances[outcome] = 1;
        return chances;
    }

    private static int UsualWounds(double[] wounds)
    {
        var chance = 0.0;
        for (var lost = wounds.Length - 1; lost > 0; lost--)
        {
            chance += wounds[lost];
            if (chance >= 0.5 - 1e-12) return lost;
        }
        return 0;
    }
}
