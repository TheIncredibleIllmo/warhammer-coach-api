using Api.Common;
using Api.Features.Armies;
using Xunit;
using static Api.Features.Armies.GetPlan;

namespace Api.UnitTests;

/// <summary>A plan for invented armies. Order of the checks: big vehicle, crowd, objectives, reach.</summary>
public sealed class ArmyPlanTests
{
    private static readonly Weapon Rifle = new("Rifle", 24, 2, 3, 4, 0, 1);
    private static readonly Weapon Knife = new("Knife", 0, 1, 4, 3, 0, 1);
    private static readonly Weapon Lance = new("Lance", 48, 2, 3, 12, 3, 6);

    private static Unit Squad(string name, params Weapon[] weapons) =>
        new(name, 5, new(6, 4, 3, 2, 6, 2)) { Weapons = weapons, Keywords = ["INFANTRY"] };

    private static Response Plan(params Unit[] units) => ArmyPlan.For(new Army("Test", true, units));

    [Fact]
    public void Every_unit_gets_the_first_job_that_fits()
    {
        var plan = Plan(
            Squad("Boss", Rifle) with { Models = 1, Keywords = ["CHARACTER", "INFANTRY"] },
            Squad("Truck", Lance) with { Models = 1, Keywords = ["VEHICLE", "TRANSPORT"] },
            Squad("Gun Line", Lance with { Count = 2 }),
            Squad("Holders", Rifle with { Count = 5 }) with { Stats = new(6, 4, 3, 2, 6, 3) },
            Squad("Blades", Knife with { Count = 5, Attacks = 5 }, Rifle) with { Stats = new(6, 4, 3, 2, 6, 1) },
            Squad("Rifles", Rifle with { Count = 5 }, Knife) with { Stats = new(6, 4, 3, 2, 6, 1) });

        Assert.Equal([Role.Lead, Role.Carry, Role.Hunt, Role.Hold, Role.Fight, Role.Shoot], plan.Jobs.Select(j => j.Role));
        Assert.Equal("gun-line", plan.Jobs[2].Id);
        Assert.All(plan.Jobs, j => Assert.False(string.IsNullOrWhiteSpace(j.Why) || string.IsNullOrWhiteSpace(j.Do)));
        Assert.Contains("15", plan.Jobs[3].Why); // 5 models with OC 3
    }

    [Fact]
    public void Two_equal_squads_are_two_jobs()
    {
        var squad = Squad("Holders", Rifle with { Count = 5 });

        Assert.Equal(["Holders", "Holders"], Plan(squad, squad).Jobs.Select(j => j.Name));
    }

    [Fact]
    public void Nobody_hunts_when_nobody_can_hurt_a_vehicle()
    {
        var plan = Plan(Squad("One", Knife with { Count = 5 }), Squad("Two", Rifle with { Count = 5 }));

        Assert.DoesNotContain(plan.Jobs, j => j.Role == Role.Hunt); // under 3 of its 12 wounds in one turn
        Assert.False(plan.Checks[0].Covered);
    }

    [Fact]
    public void A_list_with_big_guns_and_many_squads_is_ready_for_everything()
    {
        var guns = Squad("Guns", Lance with { Count = 5 }, Rifle with { Count = 5 });
        var fast = Squad("Fast", Rifle with { Count = 5, Attacks = 6 }) with { Keywords = ["INFANTRY", "DEEP STRIKE"] };
        var plan = Plan(guns, fast, fast, fast);

        Assert.Equal([true, true, true, true], plan.Checks.Select(c => c.Covered));
        Assert.Equal("Guns", plan.Checks[0].Units[0]);
        Assert.All(plan.Checks, c => Assert.InRange(c.Units.Count, 1, 3));
        Assert.All(plan.Checks, c => Assert.Equal(c.Units.Count, c.Units.Distinct().Count())); // equal squads are named once
    }

    [Fact]
    public void A_list_of_one_weak_squad_covers_nothing_and_says_so()
    {
        var plan = Plan(Squad("Alone", Knife));

        Assert.Equal([false, false, false, false], plan.Checks.Select(c => c.Covered));
        Assert.Empty(plan.Checks[3].Units); // nobody arrives, drives or runs
    }

    [Fact]
    public void Profiles_of_one_weapon_count_once_and_a_model_fights_with_one_melee_weapon()
    {
        var two = Squad("Two Modes", Lance with { Name = "Gun - low" }, Lance with { Name = "Gun - high" }, Knife, Knife with { Name = "Other Knife" });
        var one = Squad("One Mode", Lance, Knife);

        Assert.Equal(ArmyPlan.Damage(one, UnitGuide.BigVehicle, melee: false), ArmyPlan.Damage(two, UnitGuide.BigVehicle, melee: false));
        Assert.Equal(ArmyPlan.Damage(one, UnitGuide.BigVehicle, melee: true), ArmyPlan.Damage(two, UnitGuide.BigVehicle, melee: true));
    }

    [Fact]
    public void Both_languages_say_the_same_numbers()
    {
        static string Digits(Response plan) => string.Concat(plan.Jobs.Select(j => j.Why + j.Do).Concat(plan.Checks.Select(c => c.Question + c.Answer)).SelectMany(t => t).Where(char.IsDigit));
        var english = Digits(ArmyPlan.For(PracticeArmy.Army));

        Assert.NotEmpty(english);
        Assert.Equal(english, Helpers.In(Language.Spanish, () => Digits(ArmyPlan.For(PracticeArmy.Army))));
    }
}
