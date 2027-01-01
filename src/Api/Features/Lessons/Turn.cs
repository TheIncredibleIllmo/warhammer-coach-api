using Api.Common;
using Api.Features.Armies;
using Api.Features.Opponents;
using Api.Features.Training.Decks;

namespace Api.Features.Lessons;

/// <summary>One attack with its dice, and what it did.</summary>
public sealed record Clash(Attack Attack, AttackRoll Roll)
{
    /// <summary>Models of the target that this attack removed.</summary>
    public int Fallen => Attack.Take(Roll.Damage).Fallen;

    public int Left => Attack.Target.Models - Fallen;

    /// <summary>The target as it stands now: fewer models, and a hurt one stays hurt.</summary>
    public Attack After(Unit attacker, Weapon weapon) =>
        new(attacker, weapon, Attack.Target with { Models = Left }) { FirstModel = Attack.Take(Roll.Damage).Left };
}

/// <summary>
/// One whole turn of the player, with every roll already made. The holder takes the near objective and shoots,
/// the fighter moves up and charges. The enemy stands in the open, in front of the middle objective.
/// </summary>
public sealed record Turn(Unit Holder, Unit Fighter, Unit Enemy)
{
    /// <summary>The enemy's id as its army names it, the same as an attack target.</summary>
    public required string EnemyId { get; init; }

    /// <summary>Models the enemy squad had when the battle began. Earlier rounds cost it some.</summary>
    public required int Squad { get; init; }

    /// <summary>Inches from the holder to the near objective. A normal move is enough.</summary>
    public required int Walk { get; init; }

    /// <summary>Inches the charge must cover, after the fighter made its full normal move.</summary>
    public required int Distance { get; init; }

    public required Clash Shooting { get; init; }

    /// <summary>Empty when nobody is left to charge.</summary>
    public IReadOnlyList<int> ChargeDice { get; init; } = [];

    /// <summary>Null when the charge failed or nobody was left to charge.</summary>
    public Clash? Fight { get; init; }

    /// <summary>The enemy hits back. Null when nobody is left to do it, or when nobody fought.</summary>
    public Clash? Answer { get; init; }

    /// <summary>Inches from the fighter to the enemy when the turn starts.</summary>
    public int Gap => Fighter.Stats.Move + Distance;

    public bool Charged => ChargeDice.Count > 0 && ChargeDice.Sum() >= Distance;

    /// <summary>Models of the enemy that are gone at the end of the turn.</summary>
    public int Fallen => Shooting.Fallen + (Fight?.Fallen ?? 0);

    public int EnemyLeft => Enemy.Models - Fallen;

    /// <summary>The fighter steps onto the middle objective only after it fought and nobody is left.</summary>
    public bool TookMiddle => Charged && EnemyLeft == 0;

    /// <summary>False when the army has no unit that can shoot, or none that can fight, in a lesson.</summary>
    public static bool Fits(Army army)
    {
        var scene = new Scene(army, new Random(0));
        return Weapon(scene.Holder, false) is not null && Weapon(scene.Fighter, true) is not null;
    }

    public static Turn Play(Scene scene)
    {
        var (random, holder, fighter) = (scene.Random, scene.Holder, scene.Fighter);
        var enemies = Enemies(scene.Opponents);
        var (enemyId, squad) = enemies[random.Next(enemies.Count)];
        var (gun, blade) = (Weapon(holder, false)!, Weapon(fighter, true)!);
        var enemy = squad with { Models = Worn(squad, gun, blade) };
        var turn = new Turn(holder, fighter, enemy)
        {
            EnemyId = enemyId,
            Squad = squad.Models,
            Walk = Math.Max(1, holder.Stats.Move - random.Next(2, 4)), // so the models at the back get inside too
            Distance = random.Next(4, 10),
            Shooting = Roll(new(holder, gun, enemy), random),
        };
        if (turn.EnemyLeft == 0) return turn;

        turn = turn with { ChargeDice = Say.Throw(2, random) };
        if (!turn.Charged) return turn;

        turn = turn with { Fight = Roll(turn.Shooting.After(fighter, blade), random) };
        if (turn.EnemyLeft == 0) return turn;

        var weapon = Weapon(enemy, true)!;
        var answer = new Attack(enemy with { Models = turn.EnemyLeft }, weapon with { Count = Math.Min(weapon.Count, turn.EnemyLeft) }, fighter);
        return turn with { Answer = Roll(answer, random) };
    }

    /// <summary>
    /// What earlier rounds left of the squad: about as many models as both attacks remove on average, and at least two.
    /// Against a full squad the plan of the lesson would almost never work.
    /// </summary>
    private static int Worn(Unit squad, Weapon gun, Weapon blade)
    {
        var target = new UnitGuide.Target(squad.Name, squad.Models, squad.Stats) { Keywords = squad.Keywords };
        var wounds = UnitGuide.Damage(gun, target) + UnitGuide.Damage(blade, target);
        return Math.Min(squad.Models, Math.Max(2, (int)Math.Round(wounds / squad.Stats.Wounds)));
    }

    private static Clash Roll(Attack attack, Random random)
    {
        attack = attack.RollAttacks(random);
        return new(attack, attack.Roll(random));
    }

    /// <summary>Squads on foot that can hit back. The invented ones when no army has any.</summary>
    private static IReadOnlyList<(string Id, Unit Unit)> Enemies(IReadOnlyList<Opponent> opponents)
    {
        var squads = opponents.SelectMany(o => o.Units.Select(u => (Id: o.TargetId(u), Unit: u))).Where(e => Suits(e.Unit)).ToArray();
        var practice = PracticeOpponent.Opponent;
        return squads.Length > 0 ? squads : [.. practice.Units.Where(Suits).Select(u => (Id: practice.TargetId(u), Unit: u))];

        static bool Suits(Unit unit) => unit.Has("INFANTRY") && !unit.Has("CHARACTER") && Weapon(unit, true) is not null;
    }

    /// <summary>Printed numbers first, because each rolled one is a roll more. Then the one that hurts an armored squad most.</summary>
    private static Weapon? Weapon(Unit unit, bool melee) =>
        unit.Ready(melee).Where(w => w.Count > 0)
            .OrderBy(w => w.RolledAttacks is not null || w.RolledDamage is not null)
            .ThenByDescending(w => UnitGuide.Damage(w, UnitGuide.ArmoredSquad))
            .FirstOrDefault();
}
