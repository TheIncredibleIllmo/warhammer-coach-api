using Api.Features.Training.Decks;

namespace Api.Features.Armies;

/// <summary>What attack dice do on average. The one place for this, so lessons and unit pages never disagree.</summary>
public static class Odds
{
    /// <summary>The expected number of wounds that get through for one attack die. No cover and no abilities of units.</summary>
    public static double Through(Weapon weapon, Stats target)
    {
        var hits = weapon.Torrent ? 1 : Chance(weapon.Skill) + weapon.SustainedHits / 6.0;
        var lethal = weapon.Lethal && !weapon.Torrent ? 1 / 6.0 : 0;
        var wound = Chance(WoundDeck.Needed(weapon.Strength, target.Toughness));
        var critical = weapon.Devastating ? (1 + (weapon.TwinLinked ? 1 - wound : 0)) / 6.0 : 0;
        if (weapon.TwinLinked) wound += (1 - wound) * wound;
        var save = SaveDeck.Needed(new(target.Save, weapon.Ap, target.Invulnerable));
        var unsaved = save is { } needed ? 1 - Chance(needed) : 1;
        return (lethal + (hits - lethal) * (wound - critical)) * unsaved + (hits - lethal) * critical;
    }

    private static double Chance(int needed) => (7 - needed) / 6.0;
}
