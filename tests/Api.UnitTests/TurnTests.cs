using Api.Features.Armies;
using Api.Features.Lessons;
using Api.Features.Opponents;
using Xunit;

namespace Api.UnitTests;

public sealed class TurnTests
{
    private static readonly Army Army = PracticeArmy.Army;

    private static IEnumerable<Turn> Turns => Enumerable.Range(0, 500).Select(seed => Play(Army, seed));

    private static Turn Play(Army army, int seed) =>
        Turn.Play(new Scene(army, new Random(seed)) { Opponents = [PracticeOpponent.Opponent] });

    [Fact]
    public void Each_phase_starts_with_what_the_one_before_left() => Assert.All(Turns, turn =>
    {
        Assert.Equal(turn.Enemy.Models, turn.Shooting.Attack.Target.Models);
        Assert.Equal(turn.Shooting.Left == 0, turn.ChargeDice.Count == 0);
        Assert.Equal(turn.Charged, turn.Fight is not null);
        if (turn.Fight is not { } fight) return;
        Assert.Equal(turn.Shooting.Left, fight.Attack.Target.Models);
        Assert.Equal(fight.Left, turn.EnemyLeft);
        Assert.Equal(fight.Left > 0, turn.Answer is not null);
        if (turn.Answer is not { } answer) return;
        Assert.Equal(fight.Left, answer.Attack.Attacker.Models);
        Assert.InRange(answer.Attack.Weapon.Count, 1, fight.Left);
        Assert.Equal(turn.Fighter, answer.Attack.Target);
    });

    [Fact]
    public void A_turn_can_go_every_way()
    {
        var turns = Turns.ToArray();

        Assert.Contains(turns, t => t.ChargeDice.Count > 0 && !t.Charged);
        Assert.Contains(turns, t => t.Charged && t.EnemyLeft > 0);
        Assert.Contains(turns, t => t.TookMiddle);
        Assert.Contains(turns, t => t.Shooting.Roll.Through == 0);
        Assert.True(turns.Select(t => t.Enemy.Name).Distinct().Count() > 1);
    }

    /// <summary>A plan that never works teaches nothing, and one that always works neither.</summary>
    [Fact]
    public void The_plan_works_often_enough_and_not_always()
    {
        var turns = Turns.ToArray();

        Assert.InRange(turns.Count(t => t.TookMiddle) * 100 / turns.Length, 15, 50);
        Assert.InRange(turns.Count(t => t.Answer is not null) * 100 / turns.Length, 15, 60);
        Assert.All(turns, t => Assert.InRange(t.Enemy.Models, 2, t.Squad));
    }

    [Fact]
    public void Every_model_of_the_holder_reaches_the_objective() =>
        Assert.All(Turns, turn => Assert.True(turn.Walk <= turn.Holder.Stats.Move - 2));

    [Fact]
    public void A_hurt_model_stays_hurt()
    {
        var wall = new Unit("Wall", 2, new(5, 4, 3, 3, 7, 1));
        var gun = new Weapon("Gun", 24, 1, 3, 4, 0, 1);
        var clash = new Clash(new(Army.Units[0], gun, wall), new([6], [6], [1]) { Through = 2, Damage = [1, 1] });

        var next = clash.After(Army.Units[1], gun with { Damage = 2 });

        Assert.Equal((0, 2), (clash.Fallen, clash.Left));
        Assert.Equal((1, 3), next.Take([2]));
        Assert.Equal((1, 1), next.Take([2, 2]));
    }

    [Fact]
    public void The_distances_fit_the_moves() => Assert.All(Turns, turn =>
    {
        Assert.InRange(turn.Walk, 1, turn.Holder.Stats.Move);
        Assert.InRange(turn.Distance, 4, 9);
        Assert.Equal(turn.Fighter.Stats.Move + turn.Distance, turn.Gap);
        Assert.NotEqual(turn.Holder, turn.Fighter);
    });

    [Fact]
    public void The_enemy_is_a_squad_that_can_hit_back() => Assert.All(Turns, turn =>
    {
        Assert.True(turn.Enemy.Has("INFANTRY"));
        Assert.False(turn.Enemy.Has("CHARACTER"));
    });

    [Fact]
    public void Without_an_enemy_army_the_invented_one_stands_in() =>
        Assert.Contains(Turn.Play(new Scene(Army, new Random(1))).Enemy.Name, PracticeOpponent.Opponent.Units.Select(u => u.Name));

    [Fact]
    public void Printed_numbers_come_before_rolled_ones()
    {
        var gun = new Weapon("Rolled", 24, 0, 3, 9, 3, 1) { RolledAttacks = "3D6" };
        var army = Army with { Units = [.. Army.Units.Select(u => u.Id == "line-squad" ? u with { Weapons = [gun, .. u.Weapons] } : u)] };

        Assert.Equal("Long Rifle", Play(army, 1).Shooting.Attack.Weapon.Name);
    }

    [Fact]
    public void An_army_that_cannot_shoot_has_no_such_lesson()
    {
        var army = Army with { Units = [.. Army.Units.Select(u => u with { Weapons = [.. u.Weapons.Where(w => w.Melee)] })] };

        Assert.DoesNotContain(Lesson.For(army), l => l.WholeTurn);
        Assert.Contains(Lesson.For(Army), l => l.WholeTurn);
    }

    [Fact]
    public void The_same_seed_gives_the_same_turn() =>
        Assert.Equal(Play(Army, 7).Shooting.Roll.Hit, Play(Army, 7).Shooting.Roll.Hit);
}
