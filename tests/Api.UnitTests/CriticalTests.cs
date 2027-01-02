using Api.Features.Armies;
using Api.Features.Lessons;
using Xunit;
using static Api.UnitTests.Helpers;

namespace Api.UnitTests;

/// <summary>Lethal Hits (24.23) and Devastating Wounds (24.10).</summary>
public sealed class CriticalTests
{
    private static readonly Army Army = PracticeArmy.Army;
    private static readonly Unit Line = Army.Find("line-squad")!;
    private static readonly Unit Tough = Line with { Models = 5, Stats = new(6, 5, 3, 2, 6, 1) };

    private static readonly Weapon Plain = new("Test Gun", 24, 12, 3, 4, 1, 2);

    public static TheoryData<bool, bool, bool, int, bool> Kinds => new()
    {
        // lethal, devastating, twin-linked, sustained hits, torrent
        { true, false, false, 0, false },
        { true, false, true, 1, false },
        { true, false, false, 0, true }, // nobody rolls to hit, so there is no 6
        { false, true, false, 0, false },
        { false, true, true, 0, false },
        { false, true, false, 1, true },
    };

    private static Attack Make(bool lethal, bool devastating, bool twin, int sustained, bool torrent) =>
        new(Line, Plain with { Lethal = lethal, Devastating = devastating, TwinLinked = twin, SustainedHits = sustained, Torrent = torrent }, Tough);

    [Theory]
    [MemberData(nameof(Kinds))]
    public void Every_die_is_counted_once(bool lethal, bool devastating, bool twin, int sustained, bool torrent)
    {
        var attack = Make(lethal, devastating, twin, sustained, torrent);
        for (var seed = 0; seed < 300; seed++)
        {
            var roll = attack.Roll(new Random(seed));
            var kept = roll.Wound.Where(d => d >= attack.WoundNeeded).Concat(roll.WoundAgain.Where(d => d >= attack.WoundNeeded)).ToList();

            Assert.Equal(lethal ? roll.Hit.Count(d => d == 6) : 0, roll.Lethal);
            Assert.Equal(roll.Hits - roll.Lethal, roll.Wound.Count);
            Assert.Equal(roll.Lethal + kept.Count, roll.Wounds);
            Assert.Equal(devastating ? kept.Count(d => d == 6) : 0, roll.Critical);
            Assert.Equal(roll.Wounds - roll.Critical, roll.Save.Count);
            Assert.Equal(roll.Save.Count(d => d < attack.SaveNeeded) + roll.Critical, roll.Through);
            Assert.Equal(roll.Through, roll.Damage.Count);
        }
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void The_average_is_close_to_many_real_rolls(bool lethal, bool devastating, bool twin, int sustained, bool torrent)
    {
        var attack = Make(lethal, devastating, twin, sustained, torrent);
        var random = new Random(7);
        var measured = Enumerable.Range(0, 40_000).Average(_ => attack.Roll(random).Through);

        Assert.InRange(measured, attack.Dice * Odds.Through(attack.Weapon, Tough.Stats) - 0.06, attack.Dice * Odds.Through(attack.Weapon, Tough.Stats) + 0.06);
        Assert.Equal(Math.Round(attack.Dice * Odds.Through(attack.Weapon, Tough.Stats), 1), attack.Average());
    }

    [Theory]
    [InlineData("LETHAL HITS", true, false, true)]
    [InlineData("DEVASTATING WOUNDS", false, true, true)]
    [InlineData("DEVASTATING WOUNDS: INFANTRY", false, false, false)] // only against some targets
    [InlineData("LETHAL HITS, DEVASTATING WOUNDS", true, true, false)] // the player has to choose between them
    public void Reads_the_abilities(string abilities, bool lethal, bool devastating, bool ready)
    {
        var weapon = Assert.Single(DatasheetReader.Read($$"""
            DATASHEET: Test Unit

            M 6" | T 4 | SV 3+ | W 2 | LD 6+ | OC 1

            ## RANGED WEAPONS
            - Test Gun [{{abilities}}]: Range 24" | A 4 | BS 3+ | S 4 | AP -1 | D 2

            ## KEYWORDS
            INFANTRY
            """)!.Weapons);

        Assert.Equal((lethal, devastating, ready), (weapon.Lethal, weapon.Devastating, weapon.Later is null));
    }

    [Fact]
    public void The_unit_page_counts_them()
    {
        var lethal = Page(Plain with { Lethal = true, Abilities = ["LETHAL HITS"] });
        var devastating = Page(Plain with { Devastating = true, Abilities = ["DEVASTATING WOUNDS"] });

        Assert.All(new[] { UnitGuide.LightInfantry, UnitGuide.ArmoredSquad, UnitGuide.BigVehicle }, target =>
        {
            Assert.True(UnitGuide.Damage(Plain with { Lethal = true }, target) > UnitGuide.Damage(Plain, target));
            Assert.True(UnitGuide.Damage(Plain with { Devastating = true }, target) > UnitGuide.Damage(Plain, target));
        });
        Assert.Empty(lethal.NotCounted);
        Assert.Empty(devastating.NotCounted);

        static GetUnit.Profile Page(Weapon weapon) =>
            UnitGuide.For(Army with { Units = [Line with { Weapons = [weapon], Sheet = Sheet.Empty }] }, Line.Id).Must().Weapons.Single();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_lesson_explains_every_die_that_is_missing(bool lethal)
    {
        var weapon = Plain with { Attacks = 3, Lethal = lethal, Devastating = !lethal };
        var shooter = Line with { Weapons = [weapon] };
        var army = Army with { Units = [.. Army.Units.Select(u => u.Id == shooter.Id ? shooter : u)] };
        var (some, all) = (0, 0);
        for (var seed = 0; seed < 400; seed++)
        {
            var steps = GetLesson.Build(new("shoot", shooter.Id, weapon.Name, "shield-squad"), new Scene(army, new Random(seed))).Must().Steps;
            var hit = steps.Single(s => s.Title.StartsWith("Roll 1", StringComparison.Ordinal));
            var wound = steps.SingleOrDefault(s => s.Title.StartsWith("Roll 2", StringComparison.Ordinal));
            var save = steps.SingleOrDefault(s => s.Title.StartsWith("Roll 3", StringComparison.Ordinal));
            var (before, after, name) = lethal ? (hit, wound, "Lethal Hits") : (wound, save, "Devastating Wounds");
            var sixes = before?.Roll is { } roll ? roll.Dice.Concat(roll.Again).Count(d => d == 6) : 0;
            if (after is null || sixes == 0) continue;

            some++;
            Assert.Contains(name, before!.Roll!.Result);
            Assert.NotEqual(0, after.Roll?.Dice.Count); // an empty tray is no roll
            if (after.Roll is null)
            {
                all++;
                Assert.Null(after.Ask); // nothing to roll, so nothing to work out
                Assert.NotNull(after.Tip);
            }
        }

        Assert.True(some > 20 && all > 0, $"{some} lessons with a 6, {all} where every die was one");
    }
}
