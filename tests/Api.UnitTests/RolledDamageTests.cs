using Api.Features.Armies;
using Api.Features.Lessons;
using Xunit;
using static Api.UnitTests.Helpers;

namespace Api.UnitTests;

/// <summary>Weapons whose damage is rolled. Every attack that gets through rolls its own.</summary>
public sealed class RolledDamageTests
{
    private static readonly Army Army = PracticeArmy.Army;
    private static readonly Unit Line = Army.Find("line-squad")!;
    private static readonly Unit Three = Line with { Models = 3, Stats = Line.Stats with { Wounds = 3 } };

    private static Weapon Cannon(string? rolled, int damage = 0) =>
        new("Test Cannon", 24, 6, 0, 12, 6, damage) { Torrent = true, RolledDamage = rolled };

    [Theory]
    [InlineData(new int[0], 0, 3)]
    [InlineData(new[] { 2 }, 0, 1)]
    [InlineData(new[] { 2, 2 }, 1, 3)] // the second one takes 1 and loses 1
    [InlineData(new[] { 6 }, 1, 3)] // never more than one model for each attack
    [InlineData(new[] { 1, 6, 1 }, 1, 2)]
    [InlineData(new[] { 3, 3, 3 }, 3, 0)]
    [InlineData(new[] { 6, 6, 6, 6 }, 3, 0)]
    public void Damage_goes_to_one_model_at_a_time(int[] damage, int fallen, int left) =>
        Assert.Equal((fallen, left), new Attack(Line, Cannon("D6"), Three).Take(damage));

    [Theory]
    [InlineData("D6", 1, 1, 6)]
    [InlineData("D3+1", 1, 2, 4)]
    [InlineData("2D3", 2, 2, 6)]
    public void Every_attack_that_gets_through_rolls_its_own_damage(string printed, int dice, int lowest, int highest)
    {
        var attack = new Attack(Line, Cannon(printed), Three);
        HashSet<int> seen = [];
        for (var seed = 0; seed < 200; seed++)
        {
            var roll = attack.Roll(new Random(seed));

            Assert.Equal(roll.Through, roll.Damage.Count);
            Assert.Equal(roll.Through * dice, roll.DamageDice.Count);
            Assert.All(roll.Damage, d => Assert.InRange(d, lowest, highest));
            Assert.Equal(roll.Damage.Sum(), roll.DamageDice.Sum() + roll.Through * RolledNumber.Parse(printed)!.Plus);
            seen.UnionWith(roll.Damage);
        }

        Assert.Equal(highest - lowest + 1, seen.Count);
    }

    [Fact]
    public void Printed_damage_takes_no_die()
    {
        var (first, second) = (new Random(3), new Random(3));
        var roll = new Attack(Line, Cannon(null, damage: 2), Three).Roll(first);
        var dice = roll.Wound.Concat(roll.Save).Select(_ => second.Next(1, 7)).ToList();

        Assert.Equal(roll.Wound.Concat(roll.Save), dice);
        Assert.Equal(second.Next(), first.Next()); // so saved lessons keep their dice
        Assert.Empty(roll.DamageDice);
        Assert.Equal(Enumerable.Repeat(2, roll.Through), roll.Damage);
    }

    [Theory]
    [InlineData("D6")]
    [InlineData("D3+1")]
    public void The_lesson_rolls_the_damage_and_then_takes_it_off(string printed)
    {
        var walker = Army.Find("iron-walker")! with { Weapons = [Cannon(printed)] };
        var army = Army with { Units = [.. Army.Units.Select(u => u.Id == walker.Id ? walker : u.Id == Three.Id ? Three : u)] };
        for (var seed = 0; seed < 100; seed++)
        {
            var steps = GetLesson.Build(new("shoot", walker.Id, "Test Cannon", Three.Id), new Scene(army, new Random(seed))).Must().Steps;
            var rolled = steps.Index().Single(s => s.Item.Title == "How much damage?");
            var taken = steps[rolled.Index + 1];
            var roll = rolled.Item.Roll!;

            Assert.Equal("05.04", rolled.Item.Rule);
            Assert.Equal((false, null), (roll.Together, roll.Target)); // each die is its own attack, and none has to reach a number
            Assert.Equal("Take off the damage", taken.Title);
            var damage = roll.Dice.Select(d => d + RolledNumber.Parse(printed)!.Plus).ToList();
            var (fallen, _) = new Attack(walker, walker.Weapons[0], Three).Take(damage);
            Assert.Equal((fallen, $"{fallen}"), (taken.Fallen, taken.Ask!.Answer));
            Assert.Contains(taken.Ask.Answer, taken.Ask.Options);
            Assert.All(taken.Ask.Options, o => Assert.InRange(int.Parse(o), 0, Three.Models));
            Assert.Equal($"{fallen}", steps.Single(s => s.Title == "The whole attack").Table.Single(r => r.Applies).Result);
        }
    }

    [Fact]
    public void A_weapon_with_rolled_damage_can_be_the_first_choice()
    {
        var walker = Line with { Weapons = [Cannon(null, damage: 1) with { Name = "Weak" }, Cannon("D6+3") with { Name = "Strong" }] };
        var army = Army with { Units = [.. Army.Units.Select(u => u.Id == walker.Id ? walker : u)] };

        var lesson = GetLesson.Build(new("shoot", walker.Id, null, null), new Scene(army, new Random(1))).Must();

        Assert.Equal("Strong", lesson.Choice!.Weapon);
    }
}
