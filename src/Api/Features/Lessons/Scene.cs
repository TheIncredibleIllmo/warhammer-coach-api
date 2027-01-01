using Api.Common;
using Api.Features.Armies;
using Api.Features.Opponents;

namespace Api.Features.Lessons;

/// <summary>The units a lesson is played with, chosen by what they are good at.</summary>
public sealed record Scene(Army Army, Random Random)
{
    /// <summary>Armies whose units may be attacked too, named by <see cref="Opponent.TargetId"/>.</summary>
    public IReadOnlyList<Opponent> Opponents { get; init; } = [];

    /// <summary>Set for the lessons about attacks, where the player may choose who attacks whom.</summary>
    public Attack? Attack { get; init; }

    /// <summary>Set for the lesson that plays a whole turn.</summary>
    public Turn? Turn { get; init; }

    /// <summary>The squad that counts most on an objective.</summary>
    public Unit Holder => Army.Units.OrderBy(u => u.IsBig).ThenByDescending(u => u.Control).First();

    /// <summary>The unit that hits hardest in combat, big machines aside when there is a choice.</summary>
    public Unit Fighter => Best(melee: true, Army.Units.Where(u => u != Holder))?.Attacker ?? Army.Units.First(u => u != Holder);

    /// <summary>
    /// The attack the player asked for, or an easy one to begin with. An error when a chosen name does not exist
    /// or the weapon has no lesson yet. Both sides may be the same unit: two armies often bring the same one.
    /// </summary>
    public Result<Attack> Choose(bool melee, GetLesson.Request wanted)
    {
        var unit = Army.Find(wanted.Unit);
        var target = Army.Find(wanted.Target);
        if (target is null && wanted.Target is { } targetId)
        {
            target = Opponents.SelectMany(o => o.Units.Where(u => o.TargetId(u) == targetId)).FirstOrDefault();
        }

        if (unit is null && wanted.Unit is not null)
        {
            return Error.NotFound("unit", T("That unit is not in your army.", "Esa unidad no está en tu ejército."));
        }

        if (target is null && wanted.Target is not null)
        {
            return Error.NotFound("target", T("We do not know this enemy unit.", "No conocemos esta unidad enemiga."));
        }

        IEnumerable<Unit> candidates = unit is not null ? [unit] : !melee && Holder.Ready(melee).Any() ? [Holder] : Army.Units;
        if (Best(melee, candidates) is not { } attack) return NoWeapon;

        var weapon = wanted.Weapon is null ? attack.Weapon : attack.Attacker.Ready(melee).FirstOrDefault(w => w.Name == wanted.Weapon);
        return weapon is null ? NoWeapon : attack with
        {
            Weapon = weapon,
            Target = target ?? attack.Target,
            TargetId = wanted.Target ?? attack.TargetId,
        };
    }

    private static Error NoWeapon =>
        Error.NotFound("weapon", T("This unit does not have that weapon for this lesson.", "Esta unidad no tiene esa arma para esta lección."));

    private Attack? Best(bool melee, IEnumerable<Unit> units) =>
        units.SelectMany(u => u.Ready(melee).Select(w => new Attack(u, w, EasyTarget(u))))
            .OrderBy(a => a.Attacker.IsBig)
            .ThenByDescending(a => a.Average() * (RolledNumber.Parse(a.Weapon.RolledDamage)?.Average ?? a.Weapon.Damage))
            .FirstOrDefault();

    /// <summary>The easiest target to learn on: a squad with only one kind of save.</summary>
    private Unit EasyTarget(Unit attacker) =>
        Army.Units.Where(u => u != attacker)
            .OrderBy(u => u.IsBig).ThenBy(u => u.Stats.Invulnerable is not null).ThenByDescending(u => u.Models)
            .First();
}
