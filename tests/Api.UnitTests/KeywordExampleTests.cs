using Api.Features.Armies;
using Xunit;

namespace Api.UnitTests;

/// <summary>The numbers of an example come from the weapon itself. All weapons here are invented.</summary>
public sealed class KeywordExampleTests
{
    private static readonly Weapon Rifle = new("Test Rifle", 24, 2, 3, 4, 1, 1) { Count = 5 };

    private static GetUnit.Example Of(string printed, Weapon? weapon = null) =>
        KeywordExamples.For(printed, weapon) ?? throw new InvalidOperationException($"no example for {printed}");

    private static (int, bool)[] Dice(GetUnit.Example example) => [.. example.Dice!.Select(d => (d.Value, d.Works))];

    [Fact]
    public void Rapid_fire_shows_all_dice_on_both_sides_of_half_range()
    {
        var distance = Of("RAPID FIRE 2", Rifle).Distance!;

        Assert.Equal((12d, 24d, "20 dice", "10 dice"), (distance.Mark, distance.End, distance.Near, distance.Far)); // 5 × (2 + 2), 5 × 2
        Assert.Equal(4.5, Of("RAPID FIRE 1", Rifle with { Range = 9 }).Distance!.Mark);
        Assert.Equal("D6+1 dice", Of("RAPID FIRE 1", Rifle with { Count = 1, RolledAttacks = "D6" }).Distance!.Near);
        Assert.Equal("1 dice", Of("RAPID FIRE 1", Rifle with { Count = 1, Attacks = 1 }).Distance!.Far);
    }

    [Fact]
    public void Melta_shows_the_damage_on_both_sides_of_half_range()
    {
        var distance = Of("MELTA 2", Rifle with { Range = 18, RolledDamage = "D6" }).Distance!;

        Assert.Equal((9d, 18d), (distance.Mark, distance.End));
        Assert.Contains("D6+2", distance.Near);
        Assert.Contains("D6", distance.Far);
        Assert.DoesNotContain("+", distance.Far);
        Assert.Contains("6", Of("MELTA 3", Rifle with { RolledDamage = "D3+3" }).Distance!.Near); // D3+6, not D3+3+3
        Assert.Contains("D3+6", Of("MELTA 3", Rifle with { RolledDamage = "D3+3" }).Distance!.Near);
        Assert.Contains("4", Of("MELTA 3", Rifle).Distance!.Near); // 1 + 3
    }

    private static (string, string, string)[] Sums(GetUnit.Example example) => [.. example.Sums!.Select(s => (s.When, s.Parts, s.Result))];

    [Fact]
    public void Blast_shows_where_each_dice_comes_from()
    {
        Assert.Equal(
            [
                ("You shoot at 4 enemy models", "3 attacks", "3 dice"),
                ("You shoot at 5 enemy models", "3 attacks + 1 from BLAST", "4 dice"),
                ("You shoot at 10 enemy models", "3 attacks + 2 from BLAST", "5 dice"),
            ],
            Sums(Of("BLAST 1", Rifle with { Count = 1, Attacks = 3 })));
        Assert.Equal(Sums(Of("BLAST 1", Rifle)), Sums(Of("BLAST", Rifle)));
    }

    [Fact]
    public void Several_weapons_are_multiplied_at_the_end() =>
        Assert.Equal(
            [
                ("You attack 4 enemy models", "2 attacks × 5 weapons", "10 dice"),
                ("You attack 5 enemy models", "(2 attacks + 2 from CLEAVE) × 5 weapons", "20 dice"),
                ("You attack 10 enemy models", "(2 attacks + 4 from CLEAVE) × 5 weapons", "30 dice"),
            ],
            Sums(Of("CLEAVE 2", Rifle)));

    [Fact]
    public void Rolled_attacks_stay_as_they_are_printed()
    {
        var one = Sums(Of("BLAST 1", Rifle with { Count = 1, RolledAttacks = "D6" }));
        Assert.Equal(("D6 attacks", "D6 dice"), (one[0].Item2, one[0].Item3));
        Assert.Equal(("D6 attacks + 1 from BLAST", "D6+1 dice"), (one[1].Item2, one[1].Item3));

        var five = Sums(Of("BLAST 1", Rifle with { RolledAttacks = "D3+3" }));
        Assert.Equal(("(D3+3 attacks + 1 from BLAST) × 5 weapons", "5 × (D3+4) dice"), (five[1].Item2, five[1].Item3));
    }

    [Fact]
    public void Half_range_has_a_sum_beside_its_drawing()
    {
        Assert.Equal(
            [
                ("The target is at 12\" or closer", "(2 attacks + 2 from RAPID FIRE) × 5 weapons", "20 dice"),
                ("The target is farther away", "2 attacks × 5 weapons", "10 dice"),
            ],
            Sums(Of("RAPID FIRE 2", Rifle)));
        Assert.Equal(
            [
                ("The target is at 9\" or closer", "D6 damage + 2 from MELTA", "D6+2 damage for each attack"),
                ("The target is farther away", "D6 damage", "D6 damage for each attack"),
            ],
            Sums(Of("MELTA 2", Rifle with { Range = 18, RolledDamage = "D6" })));
    }

    [Fact]
    public void Extra_hits_show_a_six_a_plain_hit_and_a_miss()
    {
        var sustained = Of("SUSTAINED HITS 2", Rifle);

        Assert.Equal([(6, true), (3, true), (2, false)], Dice(sustained));
        Assert.Contains("3", sustained.Dice![0].Note); // the hit itself and 2 more
        Assert.Contains("1", sustained.Dice[1].Note);
        Assert.Equal([(6, true), (3, true), (2, false)], Dice(Of("LETHAL HITS", Rifle)));
        Assert.Equal([(6, true), (5, false)], Dice(Of("SUSTAINED HITS 1", Rifle with { Skill = 6 })));
        Assert.Null(Of("LETHAL HITS", Rifle with { Torrent = true, Skill = 0 }).Dice); // no hit roll, so no 6
    }

    [Fact]
    public void Wound_rolls_are_shown_against_a_target_as_tough_as_the_weapon_is_strong()
    {
        // S against the same T wounds on 4+ (core rules 05.02).
        var devastating = Of("DEVASTATING WOUNDS", Rifle with { Damage = 2 });
        Assert.Equal([(6, true), (4, true), (3, false)], Dice(devastating));
        Assert.Contains("2 mortal wounds", devastating.Dice![0].Note);
        Assert.Contains("T4", devastating.Text);

        Assert.Equal([(3, false), (4, true)], Dice(Of("TWIN-LINKED", Rifle)));
        Assert.Equal([(3, false), (3, true)], Dice(Of("LANCE", Rifle)));
        Assert.Equal([(1, false), (2, true)], Dice(Of("ANTI-FLY 2+", Rifle)));
    }

    [Fact]
    public void Heavy_helps_a_roll_that_just_missed_but_never_a_one()
    {
        Assert.Equal([(2, false), (2, true)], Dice(Of("HEAVY", Rifle)));

        var steady = Of("HEAVY", Rifle with { Skill = 2 });
        Assert.Null(steady.Dice);
        Assert.Contains("1", steady.Text);
    }

    [Fact]
    public void Ignoring_cover_keeps_the_skill_that_cover_makes_worse() =>
        Assert.Equal([(3, false), (3, true)], Dice(Of("IGNORES COVER", Rifle))); // 3+ becomes 4+ (13.08)

    [Fact]
    public void Torrent_turns_every_attack_into_a_hit()
    {
        var spray = Rifle with { Torrent = true, Skill = 0, Attacks = 3 };

        Assert.Equal([("You shoot with one", "3 attacks", "3 hits")], Sums(Of("TORRENT", spray with { Count = 1 })));
        Assert.Equal([("You shoot with all 5", "3 attacks × 5 weapons", "15 hits")], Sums(Of("TORRENT", spray)));
        Assert.Equal([("You shoot with one", "1 attack", "1 hit")], Sums(Of("TORRENT", spray with { Count = 1, Attacks = 1 })));
        Assert.DoesNotContain("BLAST", Of("TORRENT", spray).Text);
        Assert.Contains("BLAST", Of("TORRENT", spray with { Blast = 1 }).Text); // those dice come first
        Assert.Equal([("You shoot with all 5 at 4 enemy models", "3 attacks × 5 weapons", "15 hits")], Sums(Of("TORRENT", spray with { Blast = 1 })));
    }

    [Fact]
    public void A_bonus_to_a_roll_is_added_in_front_of_the_player()
    {
        Assert.Equal("2 + 1 = 3: hit", Of("HEAVY", Rifle).Dice![1].Note);
        Assert.Equal("3 + 1 = 4: wound", Of("LANCE", Rifle).Dice![1].Note);
    }

    [Fact]
    public void Infiltrators_also_measure_to_the_deployment_zone()
    {
        Assert.Contains("deployment zone", Of("INFILTRATORS", null).Text);
        Assert.DoesNotContain("deployment zone", Of("DEEP STRIKE", null).Text);
    }

    [Fact]
    public void Core_abilities_need_no_weapon()
    {
        Assert.Equal([(1, false), (3, true)], Dice(Of("HAZARDOUS", Rifle))); // 1-2 fails (06.03)
        Assert.Equal([(6, true), (5, false)], Dice(Of("Deadly Demise D3")));
        Assert.Contains("D3 mortal wounds", Of("Deadly Demise D3").Dice![0].Note);
        Assert.Equal([(5, true), (4, false)], Dice(Of("Feel No Pain 5+")));
        Assert.Equal((8d, 24d), (Of("Deep Strike").Distance!.Mark, Of("Deep Strike").Distance!.End)); // far enough to see both sides
        Assert.Equal(8, Of("Infiltrators").Distance!.Mark);
        Assert.Equal(12, Of("Lone Operative").Distance!.Mark);
        Assert.Equal(9, Of("Lone Operative 9\"").Distance!.Mark);
    }

    [Theory]
    [InlineData("ASSAULT")]
    [InlineData("CLOSE-QUARTERS")]
    [InlineData("PISTOL")]
    [InlineData("ONE SHOT")]
    [InlineData("PRECISION")]
    [InlineData("PSYCHIC")]
    [InlineData("EXTRA ATTACKS")]
    [InlineData("Stealth")]
    [InlineData("Scouts 6\"")]
    [InlineData("Fights First")]
    [InlineData("Firing Deck 2")]
    public void Others_are_a_small_story_without_a_picture(string printed)
    {
        var example = Of(printed, Rifle);

        Assert.NotEmpty(example.Text);
        Assert.Equal((null, null, null), (example.Dice, example.Sums, example.Distance));
    }

    [Theory]
    [InlineData("MADE UP")]
    [InlineData("Damaged 4")]
    [InlineData("HUNTER: MONSTER/VEHICLE")]
    [InlineData("INDIRECT FIRE")]
    [InlineData("ANTI-FLY")] // no number
    [InlineData("Feel No Pain")]
    [InlineData("Leader")] // the explanation says it all
    public void No_example_is_better_than_a_guess(string printed) => Assert.Null(KeywordExamples.For(printed, Rifle));

    [Fact]
    public void A_weapon_ability_without_a_weapon_has_no_example() => Assert.Null(KeywordExamples.For("RAPID FIRE 1", null));

    [Fact]
    public void Spanish_has_its_own_words()
    {
        foreach (var printed in new[] { "RAPID FIRE 2", "BLAST 1", "SUSTAINED HITS 1", "HEAVY", "TORRENT", "ASSAULT", "Deep Strike", "Feel No Pain 5+" })
        {
            var english = Of(printed, Rifle);
            var spanish = Helpers.In("es-419", () => Of(printed, Rifle));
            Assert.NotEqual(english.Text, spanish.Text);
            Assert.Equal(english.Dice?.Select(d => d.Value), spanish.Dice?.Select(d => d.Value));
            Assert.All((english.Sums ?? []).Zip(spanish.Sums ?? []), pair => Assert.NotEqual(pair.First.Parts, pair.Second.Parts));
            Assert.Equal(english.Sums?.Count, spanish.Sums?.Count);
        }
    }
}
