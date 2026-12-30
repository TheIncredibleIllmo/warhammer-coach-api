using Api.Features.Armies;
using Api.Features.Lessons;
using Xunit;
using static Api.UnitTests.Helpers;

namespace Api.UnitTests;

/// <summary>Weapons whose number of attacks is rolled.</summary>
public sealed class RolledAttacksTests
{
    private static readonly Army Army = PracticeArmy.Army;
    private static readonly Unit Line = Army.Find("line-squad")!;

    [Theory]
    [InlineData("D6", 1, 6, 0, 3.5)]
    [InlineData("d3", 1, 3, 0, 2)]
    [InlineData("2D6", 2, 6, 0, 7)]
    [InlineData("D6+2", 1, 6, 2, 5.5)]
    [InlineData("2D3+1", 2, 3, 1, 5)]
    public void Reads_what_is_printed(string printed, int dice, int sides, int plus, double average)
    {
        var number = RolledNumber.Parse(printed)!;

        Assert.Equal(new RolledNumber(dice, sides, plus), number);
        Assert.Equal(average, number.Average, 9);
        Assert.Equal(average, number.Outcomes.Sum(o => o.Key * o.Value), 9);
        Assert.Equal(1, number.Outcomes.Values.Sum(), 9);
        Assert.Equal((dice + plus, dice * sides + plus), (number.Outcomes.Keys.Min(), number.Outcomes.Keys.Max()));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("4")]
    [InlineData("D")]
    [InlineData("D8")]
    [InlineData("0D6")]
    [InlineData("D6-1")]
    [InlineData("99999999999D6")]
    [InlineData("50D6")] // no such weapon: somebody misread the photo
    public void Never_guesses(string? printed) => Assert.Null(RolledNumber.Parse(printed));

    [Theory]
    [InlineData("D6", 3, 0, 3, 6, 0)]
    [InlineData("D3+1", 2, 0, 2, 3, 2)]
    [InlineData("2D6", 2, 1, 4, 6, 2)] // Blast adds 1 for each weapon against five models
    public void Every_weapon_rolls_for_itself(string printed, int weapons, int blast, int dice, int highest, int more)
    {
        var weapon = new Weapon("Test", 24, 0, 3, 4, 0, 1) { Count = weapons, Blast = blast, RolledAttacks = printed };
        HashSet<int> seen = [];
        for (var seed = 0; seed < 100; seed++)
        {
            var attack = new Attack(Line, weapon, Line).RollAttacks(new Random(seed));

            Assert.Equal(dice, attack.Rolled!.Count);
            Assert.All(attack.Rolled, d => Assert.InRange(d, 1, highest));
            Assert.Equal(attack.Rolled.Sum() + more, attack.Dice);
            seen.UnionWith(attack.Rolled);
        }

        Assert.Equal(highest, seen.Count);
    }

    [Fact]
    public void A_printed_number_is_not_rolled()
    {
        var attack = new Attack(Line, Line.Weapons[0], Line);
        var random = new Random(1);

        Assert.Equal(attack, attack.RollAttacks(random));
        Assert.Equal(new Random(1).Next(), random.Next()); // no die was taken, so saved lessons keep their dice
    }

    [Fact]
    public void The_lesson_starts_with_the_roll_and_goes_on_with_its_result()
    {
        for (var seed = 0; seed < 50; seed++)
        {
            var steps = GetLesson.Build(new("shoot", "iron-walker", "Fire Spout", "line-squad"), new Scene(Army, new Random(seed))).Must().Steps;
            var first = steps.Index().First(s => s.Item.Roll is not null);
            var count = steps[first.Index + 1];

            Assert.Equal("01.05", first.Item.Rule);
            Assert.True(first.Item.Roll!.Together);
            Assert.Null(first.Item.Roll.Target); // nothing to reach: the dice only say how many
            Assert.StartsWith($"{first.Item.Roll.Dice.Sum()} attack", first.Item.Roll.Result);
            Assert.Equal($"{first.Item.Roll.Dice.Sum()}", count.Ask!.Answer); // one weapon, D6 attacks
            Assert.Equal("Count your dice", count.Title);
            Assert.True(count.Ask.Options.Count >= 2);
        }
    }

    [Fact]
    public void The_unit_lesson_shows_what_is_printed()
    {
        var weapon = new Weapon("Test", 99, 0, 3, 4, 0, 0) { RolledAttacks = "D6", RolledDamage = "D3+1" };
        var army = Army with { Units = [.. Army.Units.Select(u => u with { Weapons = [.. u.Weapons, weapon] })] };

        var line = GetLesson.Build(new("unit", null, null, null), new Scene(army, new Random(1))).Must().Steps.Single(s => s.Look.Any(l => l.Value == "D3+1")).Look;

        Assert.Contains(line, l => l.Value == "D6");
        Assert.DoesNotContain(line, l => l.Label is "A" or "D" && l.Value == "0");
    }

    [Fact]
    public void Other_lessons_have_no_such_step() =>
        Assert.DoesNotContain(GetLesson.Build(new("shoot", "line-squad", "Long Rifle", "line-squad"), new Scene(Army, new Random(1))).Must().Steps, s => s.Rule == "01.05");
}
