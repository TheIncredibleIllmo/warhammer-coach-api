using Api.Features.Armies;
using Xunit;

namespace Api.UnitTests;

/// <summary>
/// The expected numbers were worked out apart from this code: once exactly with fractions, once by rolling 8000 times.
/// All weapons are invented. Order of the targets: crowd (10 models), armored squad (5), heavy squad (5), big vehicle (12 wounds).
/// </summary>
public sealed class UsualDamageTests
{
    private static readonly UnitGuide.Target Heavy = new("Heavy", 5, new(0, 5, 2, 3, 0, 0, 4)) { Keywords = ["INFANTRY"] };

    private static int[] Against(Weapon weapon) =>
        [.. new[] { UnitGuide.LightInfantry, UnitGuide.ArmoredSquad, Heavy, UnitGuide.BigVehicle }.Select(t => UsualDamage.For(weapon, t).Usual)];

    [Fact]
    public void Never_more_than_the_target_has() =>
        // The average is 13.9 wounds, and the crowd has 10 models. Blast adds 2 dice per weapon against it, 1 against the squads.
        Assert.Equal([10, 3, 1, 1], Against(new("Flamer", 12, 3, 0, 5, 1, 1) { Count = 5, Torrent = true, Blast = 1 }));

    [Fact]
    public void What_is_left_over_after_a_model_is_gone_is_lost() =>
        // Two damage on a model with three wounds: each model takes two attacks, and the fourth wound is lost.
        Assert.Equal([8, 5, 1, 4], Against(new("Great Hammer", 0, 3, 3, 8, 2, 2) { Count = 5 }));

    [Fact]
    public void Rolled_damage_counts_with_the_chance_of_each_number() =>
        Assert.Equal([1, 1, 0, 5], Against(new("Beam", 48, 2, 3, 12, 4, 0) { RolledDamage = "D6+2" }));

    [Fact]
    public void Extra_hits_and_a_second_wound_roll_count() =>
        Assert.Equal([5, 1, 0, 2], Against(new("Twin Cannon", 24, 6, 3, 6, 2, 1) { TwinLinked = true, SustainedHits = 1 }));

    [Fact]
    public void Each_weapon_rolls_its_own_attacks_and_sixes_skip_rolls() =>
        Assert.Equal([2, 1, 0, 2], Against(new("Wild Gun", 24, 0, 3, 4, 0, 2) { Count = 2, RolledAttacks = "D6", Lethal = true, Devastating = true }));

    [Fact]
    public void A_weak_weapon_usually_does_nothing() => Assert.Equal([0, 0, 0, 0], Against(new("Pea Shooter", 12, 1, 4, 3, 0, 1)));

    [Fact]
    public void A_weapon_nobody_carries_counts_as_one() =>
        Assert.Equal(Against(new("Beam", 48, 2, 3, 12, 4, 3)), Against(new("Beam", 48, 2, 3, 12, 4, 3) { Count = 0 }));

    [Fact]
    public void A_weapon_that_may_not_attack_the_target_does_nothing()
    {
        var hook = new Weapon("Hook", 0, 20, 2, 12, 4, 3) { Abilities = ["HUNTER: MONSTER/VEHICLE"] };

        Assert.Equal(0, UsualDamage.For(hook, UnitGuide.LightInfantry).Lucky);
        Assert.True(UsualDamage.For(hook, UnitGuide.BigVehicle).Usual > 0);
    }

    [Fact]
    public void A_weapon_that_cannot_be_read_does_nothing() =>
        Assert.Equal([0, 0, 0, 0], Against(new("Odd", 24, 9, 3, 9, 3, 0) { RolledDamage = "D5" }));

    [Fact]
    public void One_big_shot_is_for_the_vehicle_although_it_usually_misses()
    {
        var missile = new Weapon("Missile", 48, 1, 3, 14, 3, 0) { RolledDamage = "D6+1" };
        var (squad, vehicle) = (UsualDamage.For(missile, UnitGuide.ArmoredSquad), UsualDamage.For(missile, UnitGuide.BigVehicle));

        Assert.Equal((0, 1, 0.0926), (squad.Usual, squad.Lucky, Math.Round(squad.Share, 4)));
        Assert.Equal((0, 5, 0.1389), (vehicle.Usual, vehicle.Lucky, Math.Round(vehicle.Share, 4)));
    }

    [Fact]
    public void The_average_never_counts_more_than_the_target_has()
    {
        var crowd = UsualDamage.For(new("Flamer", 12, 3, 0, 5, 1, 1) { Count = 5, Torrent = true, Blast = 1 }, UnitGuide.LightInfantry);

        Assert.Equal((10, 10, 0.9939), (crowd.Usual, crowd.Lucky, Math.Round(crowd.Share, 4)));
    }
}
