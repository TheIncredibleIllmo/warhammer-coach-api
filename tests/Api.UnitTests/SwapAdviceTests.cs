using Api.Common;
using Api.Features.Armies;
using Xunit;

namespace Api.UnitTests;

/// <summary>Every unit, weapon and price in here is invented.</summary>
public sealed class SwapAdviceTests
{
    private static readonly Weapon Claw = new("Claw", 0, 3, 3, 8, 2, 2);
    private static readonly Weapon Drill = new("Drill", 0, 3, 3, 12, 3, 3);
    private static readonly Weapon Sabre = new("Sabre", 0, 5, 3, 5, 2, 1);
    private static readonly Weapon Carbine = new("Carbine", 24, 2, 3, 4, 0, 1) { RapidFire = 2, Abilities = ["RAPID FIRE 2"] };
    private static readonly Weapon Sprayer = new("Sprayer", 24, 12, 3, 4, 0, 1);
    private static readonly Weapon Lance = new("Lance", 36, 2, 3, 12, 3, 4);

    private const string AnyNumber = "Any number of Guard models can each have their Claw replaced with 1 Drill.";
    private const string OneInFive = "For every 5 models in this unit, 1 Guard model can have their Carbine replaced with one of the following\n- 1 Sprayer\n- 1 Lance and 1 Carbine (that model's Carbine cannot be replaced)";
    private const string Leader = "The Guard Leader can have their Claw replaced with one of the following:\n- 1 Drill\n- 1 Sabre";

    private const string Prices = """
        # POINTS

        ## Guard Squad weapon options
        Drill: 5 each, replaces the Claw of any Guard (not shown for the Leader)
        For every 5 models, 1 Guard can replace the Carbine with one of:
          Sprayer: no cost
          Lance and 1 Carbine: 10

        ## Other Squad weapon options
        Lance: 1
        """;

    private static Unit Squad(IReadOnlyList<string> rules, params Weapon[] carried) => new("Guard Squad", 5, new(5, 5, 2, 3, 6, 1))
    {
        Weapons = carried,
        Keywords = ["INFANTRY"],
        Sheet = new Sheet([Claw, Drill, Sabre, Carbine, Sprayer, Lance]) { Swaps = rules },
    };

    private static IReadOnlyList<GetSwaps.Swap> For(Unit unit, int? spare = 20, string prices = Prices) =>
        SwapAdvice.For(new Army("Test", true, [unit]), prices, spare).Swaps;

    [Fact]
    public void It_buys_as_many_as_the_free_points_pay()
    {
        var unit = Squad([AnyNumber], Claw with { Count = 5 });

        var swap = Assert.Single(For(unit, 12));
        Assert.Equal(("guard-squad", "Guard Squad", "Claw", "Drill", 2, 10), (swap.UnitId, swap.Unit, swap.From, swap.To, swap.Count, swap.Points));
        Assert.Equal(5, Assert.Single(For(unit, 100)).Count);
        Assert.Empty(For(unit, 4));
    }

    [Fact]
    public void The_numbers_are_the_average_of_the_weapons_that_change()
    {
        var swap = Assert.Single(For(Squad([AnyNumber], Claw with { Count = 5 }), 12));

        Assert.Equal(3, swap.Changes.Count);
        UnitGuide.Target[] targets = [UnitGuide.LightInfantry, UnitGuide.ArmoredSquad, UnitGuide.BigVehicle];
        foreach (var (change, target) in swap.Changes.Zip(targets))
        {
            Assert.Equal(Math.Round(UnitGuide.Damage(Claw with { Count = 2 }, target), 1), change.Before);
            Assert.Equal(Math.Round(UnitGuide.Damage(Drill with { Count = 2 }, target), 1), change.After);
            Assert.Equal(target.Models * target.Stats.Wounds, change.Of);
        }
    }

    [Fact]
    public void A_slot_that_is_taken_is_exchanged_and_the_price_is_the_difference()
    {
        var unit = Squad([OneInFive], Carbine with { Count = 4 }, Sprayer with { Count = 1 });

        var swap = Assert.Single(For(unit));
        Assert.Equal(("Sprayer", "Lance and 1 Carbine", 1, 10), (swap.From, swap.To, swap.Count, swap.Points));
        // The Carbine comes back with the Lance, so it counts after the swap.
        var vehicle = UnitGuide.BigVehicle;
        Assert.Equal(Math.Round(UnitGuide.Damage(Lance with { Count = 1 }, vehicle) + UnitGuide.Damage(Carbine with { Count = 1 }, vehicle), 1), swap.Changes[2].After);
        Assert.Equal(["RAPID FIRE 2"], swap.NotCounted);
    }

    [Fact]
    public void A_free_slot_takes_the_weapon_from_the_printed_one()
    {
        var swaps = For(Squad([OneInFive], Carbine with { Count = 5 }));

        Assert.Equal([("Carbine", "Lance and 1 Carbine", 10), ("Carbine", "Sprayer", 0)], swaps.Select(s => (s.From!, s.To, s.Points!.Value)).OrderBy(s => s.Item2));
        Assert.All(swaps, s => Assert.Equal(1, s.Count));
    }

    [Fact]
    public void A_big_squad_has_more_slots()
    {
        var unit = Squad([OneInFive], Carbine with { Count = 10 }) with { Models = 10 };

        Assert.Contains(For(unit), s => s is { To: "Sprayer", Count: 2, Points: 0 });
        Assert.Contains(For(unit, 10), s => s is { To: "Lance and 1 Carbine", Count: 1, Points: 10 });
    }

    [Fact]
    public void The_price_of_a_leader_is_never_guessed()
    {
        var swaps = For(Squad([Leader], Claw with { Count = 4 }, Sabre with { Count = 1 }));

        // Back to the printed Claw, or on to the Drill.
        Assert.Equal(["Claw", "Drill"], swaps.Select(s => s.To).Order());
        Assert.All(swaps, s => Assert.Equal(("Sabre", 1), (s.From, s.Count)));
        Assert.All(swaps, s => Assert.Null(s.Points));
    }

    [Fact]
    public void It_says_nothing_when_it_cannot_tell_who_carries_what()
    {
        Assert.Empty(For(Squad([Leader], Claw with { Count = 3 }, Sabre with { Count = 1 }, Drill with { Count = 1 })));
        Assert.Empty(For(Squad(["This model may do something nobody foresaw with its Claw."], Claw with { Count = 5 })));
        Assert.Empty(For(Squad(["Any number of Guard models can each have their Claw replaced with 1 Spoon."], Claw with { Count = 5 })));
        Assert.Empty(For(Squad(["Any number of Guard models can each have their Claw replaced with 1 Lance."], Claw with { Count = 5 })));
    }

    [Fact]
    public void The_leader_keeps_his_own_weapon()
    {
        var swap = Assert.Single(For(Squad([Leader, AnyNumber], Claw with { Count = 5 }), 100), s => s.Points is not null);

        Assert.Equal(4, swap.Count);
    }

    [Theory]
    [InlineData("This model's Carbine can be replaced with 1 Lance.", "Carbine")]
    [InlineData("This model can be equipped with 1 Lance.", null)]
    public void A_single_model_can_swap_or_add_a_weapon(string rule, string? from)
    {
        var unit = Squad([rule], Carbine) with { Models = 1 };

        var swap = Assert.Single(For(unit));
        Assert.Equal((from, "Lance", 1), (swap.From, swap.To, swap.Count));
        Assert.Null(swap.Points); // its price stands under another unit
        if (from is null) Assert.All(swap.Changes, c => Assert.Equal(0, c.Before));
        Assert.Empty(For(unit with { Weapons = [Carbine, Lance] }));
    }

    [Fact]
    public void It_warns_about_a_weapon_that_works_once_or_hurts_its_own_unit()
    {
        var rocket = Lance with { Name = "Rocket", Abilities = ["ONE SHOT"] };
        var unit = Squad(["This model can be equipped with 1 Rocket."], Carbine) with { Models = 1 };
        GetSwaps.Swap With(params Weapon[] profiles) => Assert.Single(For(unit with { Sheet = unit.Sheet with { Weapons = profiles } }));

        Assert.Equal(["You can fire the Rocket only once in the whole battle."], With(rocket).Careful);
        // One dangerous profile is enough.
        Assert.Equal(["The Rocket can hurt your own unit when you use it."],
            With(rocket with { Name = "Rocket - Safe", Abilities = [] }, rocket with { Name = "Rocket - Hot", Abilities = ["HAZARDOUS"] }).Careful);
        Assert.Empty(With(rocket with { Abilities = [] }).Careful);
    }

    [Fact]
    public void It_never_changes_more_weapons_than_the_unit_carries()
    {
        // Five models, but only three of them carry the weapon.
        var swap = Assert.Single(For(Squad([AnyNumber], Claw with { Count = 3 }), 100));

        Assert.Equal((3, 15), (swap.Count, swap.Points));
    }

    [Fact]
    public void Two_weapons_are_joined_in_the_language_of_the_player()
    {
        var squad = Squad([OneInFive], Carbine with { Count = 5 });

        Assert.Contains("Lance y 1 Carbine", Helpers.In(Language.Spanish, () => For(squad)).Select(s => s.To));
        Assert.Contains("Lance and 1 Carbine", For(squad).Select(s => s.To));
    }

    [Fact]
    public void A_slot_that_is_still_free_can_be_filled()
    {
        // Ten models have two slots, and only one of them is taken.
        var squad = Squad([OneInFive], Carbine with { Count = 9 }, Sprayer with { Count = 1 }) with { Models = 10 };

        var swaps = For(squad);

        Assert.Contains(swaps, s => (s.From, s.To, s.Count) == ("Carbine", "Lance and 1 Carbine", 1));
        Assert.Contains(swaps, s => (s.From, s.To, s.Count) == ("Carbine", "Sprayer", 1));
        // The taken slot can be exchanged too.
        Assert.Contains(swaps, s => (s.From, s.To, s.Count) == ("Sprayer", "Lance and 1 Carbine", 1));
    }

    [Fact]
    public void Each_of_two_different_options_can_be_exchanged()
    {
        // Both slots are taken, each by another option.
        var squad = Squad([OneInFive], Carbine with { Count = 9 }, Sprayer with { Count = 1 }, Lance with { Count = 1 }) with { Models = 10 };

        var swaps = For(squad);

        Assert.Contains(swaps, s => (s.From, s.To, s.Count) == ("Sprayer", "Lance and 1 Carbine", 1));
        Assert.Contains(swaps, s => (s.From, s.To, s.Count) == ("Lance and 1 Carbine", "Sprayer", 1));
        Assert.DoesNotContain(swaps, s => s.From == "Carbine");
    }

    [Fact]
    public void A_melee_and_ranged_pair_can_replace_another_pair()
    {
        var squad = Squad(["This model's Claw and Carbine can be replaced with 1 Drill and 1 Lance."], Claw with { Count = 1 }, Carbine with { Count = 1 }) with { Models = 1 };

        var swap = Assert.Single(For(squad));

        Assert.Equal("Drill and 1 Lance", swap.To);
    }

    [Fact]
    public void A_pair_never_replaces_a_single_weapon_of_one_kind() =>
        Assert.Empty(For(Squad(["This model's Claw can be replaced with 1 Drill and 1 Lance."], Claw with { Count = 1 }) with { Models = 1 }));

    [Fact]
    public void A_swap_that_makes_nothing_better_is_left_out() =>
        Assert.Empty(For(Squad(["Any number of Guard models can each have their Drill replaced with 1 Claw."], Drill with { Count = 5 })));

    [Fact]
    public void Known_prices_come_first_and_never_more_than_five()
    {
        // Two swaps with a price and two without. The second squad has four, all without.
        var squad = Squad([Leader, OneInFive], Claw with { Count = 4 }, Sabre with { Count = 1 }, Carbine with { Count = 5 });
        var swaps = SwapAdvice.For(new Army("Test", true, [squad with { Name = "Third Squad" }, squad]), Prices, 20).Swaps;

        Assert.Equal(5, swaps.Count);
        Assert.Equal([false, false, true, true, true], swaps.Select(s => s.Points is null));
        Assert.All(swaps.Take(2), s => Assert.Equal("Guard Squad", s.Unit));
    }

    [Fact]
    public void Two_equal_squads_give_one_idea()
    {
        var unit = Squad([AnyNumber], Claw with { Count = 5 });

        Assert.Single(SwapAdvice.For(new Army("Test", true, [unit, unit]), Prices, 20).Swaps);
    }

    [Fact]
    public void Without_prices_or_a_limit_it_still_answers()
    {
        var unit = Squad([AnyNumber], Claw with { Count = 5 });

        Assert.Equal((1, null), (For(unit, 20, "").Single().Count, For(unit, 20, "").Single().Points));
        // No limit in the list: the price of one, and the player decides.
        Assert.Equal((1, 5), (For(unit, null).Single().Count, For(unit, null).Single().Points));
        Assert.Null(SwapAdvice.For(new Army("Test", true, [unit]), Prices, null).Spare);
    }

    [Fact]
    public void The_practice_army_gets_none()
    {
        var army = new Army("Practice", false, [Squad([AnyNumber], Claw with { Count = 5 })]);

        Assert.Empty(SwapAdvice.For(army, Prices, 20).Swaps);
    }

    [Fact]
    public void The_reason_says_what_gets_better_and_what_gets_worse()
    {
        var unit = Squad([OneInFive], Carbine with { Count = 4 }, Sprayer with { Count = 1 });
        var english = Assert.Single(For(unit));
        var spanish = Helpers.In(Language.Spanish, () => Assert.Single(For(unit)));

        var (light, _, vehicle) = (english.Changes[0], english.Changes[1], english.Changes[2]);
        Assert.Equal(["a crowd of light soldiers", "an armored squad", "a big vehicle"], english.Changes.Select(c => c.Target));
        Assert.Equal(["una multitud de soldados ligeros", "una escuadra blindada", "un vehículo grande"], spanish.Changes.Select(c => c.Target));
        Assert.True(vehicle.After > vehicle.Before && light.After < light.Before);
        Assert.Equal("Better against an armored squad and a big vehicle. Worse against a crowd of light soldiers.", english.Why);
        Assert.Equal("Mejor contra una escuadra blindada y un vehículo grande. Peor contra una multitud de soldados ligeros.", spanish.Why);
    }
}
