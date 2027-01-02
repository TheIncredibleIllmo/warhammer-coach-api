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

    [Theory]
    [InlineData(8)]
    [InlineData(12)]
    public void Shoot_advice_uses_the_range_of_the_most_damaging_carried_gun(int range)
    {
        var shooter = Squad("Flame Squad", Rifle, Rifle with { Name = "Flamer", Range = range, Count = 4 },
            Lance with { Count = 0 }) with
        { Models = 3 };
        var army = new Army("Test", true, [Squad("Holders"), shooter]);
        var job = ArmyPlan.For(army).Jobs[1];
        var spanish = Helpers.In(Language.Spanish, () => ArmyPlan.For(army).Jobs[1]);

        Assert.Equal(Role.Shoot, job.Role);
        Assert.Equal($"Its strongest gun only reaches {range}\". Get close first, in a transport or behind terrain, and then shoot.", job.Do);
        Assert.Equal($"Su arma más fuerte solo alcanza {range}\". Primero acércate, en un transporte o detrás del terreno, y luego dispara.", spanish.Do);
    }

    [Fact]
    public void Shoot_advice_keeps_the_good_view_when_the_strongest_gun_reaches_past_twelve()
    {
        var shooter = Squad("Rifles", Rifle with { Range = 13, Count = 4 },
            Rifle with { Name = "Sidearm", Range = 8 }) with
        { Models = 3 };
        var job = Plan(Squad("Holders"), shooter).Jobs[1];

        Assert.Equal(Role.Shoot, job.Role);
        Assert.StartsWith("Find a place in cover with a good view", job.Do);
    }

    [Fact]
    public void Of_two_equally_strong_guns_the_longer_one_decides()
    {
        var shooter = Squad("Rifles", Rifle with { Name = "Short", Range = 8, Count = 4 }, Rifle with { Name = "Long", Range = 24, Count = 4 }) with { Models = 3 };

        Assert.StartsWith("Find a place in cover with a good view", Plan(Squad("Holders"), shooter).Jobs[1].Do);
    }

    [Fact]
    public void Damage_checks_keep_the_totals_and_name_the_first_of_the_best_units()
    {
        var gun = Lance with { Attacks = 12, Damage = 1, Torrent = true };
        var army = new Army("Test", true, [Squad("Scouts", Knife), Squad("Flame Squad", gun), Squad("Backup", gun)]);
        var checks = ArmyPlan.For(army).Checks;
        var spanish = Helpers.In(Language.Spanish, () => ArmyPlan.For(army).Checks);

        Assert.True(checks[0].Covered);
        Assert.True(checks[1].Covered);
        Assert.Contains("they usually take 13 wounds", checks[0].Answer);
        Assert.Contains("they usually remove 20 light soldiers", checks[1].Answer);
        Assert.Contains("Your best unit for this is Flame Squad: about 7 on its own.", checks[0].Answer);
        Assert.Contains("Your best unit for this is Flame Squad: about 10 on its own.", checks[1].Answer);
        Assert.Contains("Tu mejor unidad para esto es Flame Squad: unos 7 por sí sola.", spanish[0].Answer);
        Assert.Contains("Tu mejor unidad para esto es Flame Squad: unos 10 por sí sola.", spanish[1].Answer);
    }

    [Fact]
    public void Damage_checks_omit_the_best_unit_sentence_when_its_damage_rounds_to_zero()
    {
        var checks = Plan(Squad("Scouts", Knife)).Checks;

        Assert.Equal(["Scouts"], checks[0].Units);
        Assert.Equal(["Scouts"], checks[1].Units);
        Assert.DoesNotContain("Your best unit", checks[0].Answer);
        Assert.DoesNotContain("Your best unit", checks[1].Answer);
    }

    [Fact]
    public void Hold_reason_explains_oc_in_both_languages()
    {
        var army = new Army("Test", true, [Squad("Holders")]);
        var job = Assert.Single(ArmyPlan.For(army).Jobs);
        var spanish = Helpers.In(Language.Spanish, () => Assert.Single(ArmyPlan.For(army).Jobs));

        Assert.Equal(Role.Hold, job.Role);
        Assert.Equal("5 models with OC 2 count 10 on an objective. OC is how much each model counts there.", job.Why);
        Assert.Equal("5 miniaturas con OC 2 cuentan 10 en un objetivo. OC es cuánto cuenta cada miniatura ahí.", spanish.Why);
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
