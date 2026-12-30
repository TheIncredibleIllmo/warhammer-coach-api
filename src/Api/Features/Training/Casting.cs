using Api.Features.Armies;

namespace Api.Features.Training;

/// <summary>
/// Puts the player's own units on a card: "Strength 5" becomes the Strength of a weapon they own.
/// Numbers that nobody in the army has stay as they are.
/// </summary>
public static class Casting
{
    public static string Strength => T("Strength", "Fuerza");
    public static string Ap => "AP";
    public static string Skill => T("Ballistic Skill", "Habilidad de Proyectiles");
    public static string Toughness => T("Toughness", "Resistencia");
    public static string Save => T("Save", "Salvación");
    public static string Ward => "Invulnerable";

    public static IReadOnlyList<Fact> Cast(Card card, Army army)
    {
        string[] ofWeapon = [Strength, Ap, Skill];
        string[] ofTarget = [Toughness, Save, Ward];
        var weapon = army.Units
            .SelectMany(u => u.Weapons.Select(w => (Unit: u, Weapon: w)))
            .Where(x => Fits(Strength, x.Weapon.Strength) && Fits(Ap, x.Weapon.Ap) && FitsSkill(x.Weapon))
            .Select(x => new Fact("", "", $"{x.Weapon.Name} ({x.Unit.Name})", x.Unit.Kind))
            .FirstOrDefault();
        var target = army.Units
            .Where(u => Fits(Toughness, u.Stats.Toughness) && Fits(Save, u.Stats.Save) && FitsWard(u.Stats.Invulnerable))
            .Select(u => new Fact("", "", u.Name, u.Kind))
            .FirstOrDefault();

        return [.. card.Facts.Select(fact =>
            ofWeapon.Contains(fact.Label) ? fact with { Of = weapon?.Of, Kind = weapon?.Kind }
            : ofTarget.Contains(fact.Label) ? fact with { Of = target?.Of, Kind = target?.Kind }
            : fact)];

        string? Value(string label) => card.Facts.FirstOrDefault(f => f.Label == label)?.Value.Trim('+', '-');
        bool Fits(string label, int number) => Value(label) is not { } value || value == $"{number}";
        bool FitsSkill(Weapon w) => Value(Skill) is not { } value || (!w.Melee && !w.Torrent && value == $"{w.Skill}");
        bool FitsWard(int? ward) => Value(Save) is null || Value(Ward) == (ward is null ? null : $"{ward}");
    }
}
