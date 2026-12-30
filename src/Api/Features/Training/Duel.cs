using System.Collections.Frozen;
using Api.Features.Training.Decks;

namespace Api.Features.Training;

public sealed record DuelRoll(
    IReadOnlyList<int> Hit, IReadOnlyList<int> Wound, IReadOnlyList<int> Save, int Through);

/// <summary>One attack to guess the outcome of. Damage is ignored.</summary>
public sealed record Duel(string Key, int Attacks, int Skill, int Strength, int Toughness, SaveDeck.SaveProfile Save)
{
    public static readonly FrozenDictionary<string, Duel> All = new[]
    {
        Create(new(4, 3), new(8, 10), new(2, 4, 4)),
        Create(new(5, 2), new(10, 5), new(3, 4, null)),
        Create(new(6, 3), new(9, 10), new(3, 3, null)),
        Create(new(8, 4), new(5, 5), new(4, 1, null)),
        Create(new(10, 3), new(4, 4), new(3, 0, null)),
        Create(new(10, 2), new(5, 4), new(2, 1, null)),
        Create(new(12, 4), new(4, 3), new(5, 2, null)),
        Create(new(12, 3), new(6, 6), new(4, 2, 5)),
        Create(new(15, 5), new(3, 4), new(6, 0, null)),
        Create(new(16, 3), new(4, 5), new(2, 0, null)),
        Create(new(18, 4), new(3, 6), new(3, 1, null)),
        Create(new(20, 5), new(5, 10), new(2, 3, 4)),
    }.ToFrozenDictionary(d => d.Key);

    private int HitNeeded => HitDeck.Needed(Skill, cover: false);

    private int WoundNeeded => WoundDeck.Needed(Strength, Toughness);

    private int? SaveNeeded => SaveDeck.Needed(Save);

    /// <summary>The expected number of wounds through, rounded to 1 decimal.</summary>
    public double Average()
    {
        var saveFails = SaveNeeded is { } needed ? 1 - Chance(needed) : 1;
        return Math.Round(Attacks * Chance(HitNeeded) * Chance(WoundNeeded) * saveFails, 1);
    }

    /// <summary>Only hits roll to wound, and only wounds roll to save.</summary>
    public DuelRoll Roll(Random random)
    {
        var hit = RollDice(Attacks, random);
        var wound = RollDice(hit.Count(d => d >= HitNeeded), random);
        var wounds = wound.Count(d => d >= WoundNeeded);

        if (SaveNeeded is not { } needed) return new DuelRoll(hit, wound, [], wounds);

        var save = RollDice(wounds, random);
        return new DuelRoll(hit, wound, save, save.Count(d => d < needed));
    }

    private static double Chance(int needed) => (7 - needed) / 6.0;

    private static List<int> RollDice(int count, Random random) =>
        [.. Enumerable.Range(0, count).Select(_ => random.Next(1, 7))];

    private static Duel Create(
        (int Attacks, int Skill) shooter, (int Strength, int Toughness) matchup, SaveDeck.SaveProfile save)
    {
        var key = $"duel-{shooter.Attacks}-{shooter.Skill}-{matchup.Strength}-{matchup.Toughness}"
            + $"-{save.Save}-{save.Ap}-{save.Invulnerable ?? 0}";

        return new Duel(key, shooter.Attacks, shooter.Skill, matchup.Strength, matchup.Toughness, save);
    }
}
