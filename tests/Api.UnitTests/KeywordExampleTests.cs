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

    [Theory]
    [InlineData("BLAST 1", 10, 15, 20)] // 5 × 2, and 5 more for every 5 models in the target
    [InlineData("BLAST", 10, 15, 20)]
    [InlineData("CLEAVE 2", 10, 20, 30)]
    public void Blast_and_cleave_count_every_five_models(string printed, double four, double five, double ten)
    {
        var bars = Of(printed, Rifle).Bars!;

        Assert.Equal([four, five, ten], bars.Select(b => b.Value));
        Assert.Equal([false, false, true], bars.Select(b => b.Best));
        Assert.Contains("4", bars[0].Label);
        Assert.Contains("10", bars[2].Label);
    }

    [Fact]
    public void Rolled_attacks_are_shown_as_an_average_and_say_so()
    {
        var example = Of("BLAST 1", Rifle with { Count = 1, RolledAttacks = "D6" });

        Assert.Equal([3.5, 4.5, 5.5], example.Bars!.Select(b => b.Value));
        Assert.Contains("average", example.Text);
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
    public void Torrent_compares_hits_with_a_weapon_that_has_to_roll()
    {
        var bars = Of("TORRENT", Rifle with { Torrent = true, Skill = 0, Attacks = 6, Count = 1 }).Bars!;

        Assert.Equal([(4d, false), (6d, true)], bars.Select(b => (b.Value, b.Best))); // 3+ hits 4 times in 6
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
    [InlineData("Leader")]
    [InlineData("Stealth")]
    [InlineData("Scouts 6\"")]
    [InlineData("Fights First")]
    [InlineData("Firing Deck 2")]
    public void Others_are_a_small_story_without_a_picture(string printed)
    {
        var example = Of(printed, Rifle);

        Assert.NotEmpty(example.Text);
        Assert.Equal((null, null, null), (example.Dice, example.Bars, example.Distance));
    }

    [Theory]
    [InlineData("MADE UP")]
    [InlineData("Damaged 4")]
    [InlineData("HUNTER: MONSTER/VEHICLE")]
    [InlineData("INDIRECT FIRE")]
    [InlineData("ANTI-FLY")] // no number
    [InlineData("Feel No Pain")]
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
        }
    }
}
