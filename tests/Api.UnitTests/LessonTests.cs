using Api.Common;
using Api.Features.Armies;
using Api.Features.Lessons;
using Xunit;

namespace Api.UnitTests;

public sealed class LessonTests
{
    /// <summary>The app lights a number on the card of the side it belongs to.</summary>
    [Fact]
    public void Numbers_of_the_other_side_are_marked()
    {
        var checkedLooks = 0;
        foreach (var lesson in Lesson.For(PracticeArmy.Army))
        {
            for (var seed = 0; seed < 50; seed++)
            {
                var built = GetLesson.Build(new(lesson.Id, null, null, null), new Scene(PracticeArmy.Army, new Random(seed))).Must();
                if (built.Cast is not [var yours, var theirs] || yours.Name == theirs.Name) continue;
                foreach (var look in built.Steps.SelectMany(s => s.Look).Where(l => l.Of == yours.Name || l.Of == theirs.Name))
                {
                    Assert.True(look.Enemy == (look.Of == theirs.Name), $"{lesson.Id}: {look}");
                    checkedLooks++;
                }
            }
        }

        Assert.True(checkedLooks > 100);
    }

    private static readonly Army Army = PracticeArmy.Army;
    private static readonly Unit Line = Army.Find("line-squad")!;
    private static readonly Unit Shield = Army.Find("shield-squad")!;

    public static TheoryData<string> Ids => [.. Lesson.For(Army).Select(l => l.Id)];

    [Theory]
    [MemberData(nameof(Ids))]
    public void Every_question_of_a_lesson_can_be_answered(string id)
    {
        // Many seeds, because the dice decide which steps appear.
        for (var seed = 0; seed < 200; seed++)
        {
            var lesson = GetLesson.Build(new(id, null, null, null), new Scene(Army, new Random(seed))).Must();

            Assert.InRange(lesson.Steps.Count, 3, 14);
            Assert.All(lesson.Steps, step =>
            {
                Assert.NotEmpty(step.Title);
                Assert.NotEmpty(step.Rule);
                if (step.Ask is not { } ask) return;
                Assert.Contains(ask.Answer, ask.Options);
                Assert.True(ask.Options.Count > 1 && ask.Options.Distinct().Count() == ask.Options.Count, $"{step.Title}: {string.Join(", ", ask.Options)}");
            });
        }
    }

    [Fact]
    public void Nobody_hits_back_when_the_whole_squad_fell()
    {
        HashSet<bool> seen = [];
        for (var seed = 0; seed < 200; seed++)
        {
            var lesson = GetLesson.Build(new("fight", null, null, null), new Scene(Army, new Random(seed))).Must();
            var models = lesson.Cast[1].Models;
            var damage = lesson.Steps.Single(s => s.Title == "Take off the damage");
            var wiped = damage.Fallen == models;

            Assert.All(damage.Ask!.Options, option => Assert.InRange(int.Parse(option), 0, models));
            Assert.Equal(wiped, lesson.Steps.Any(s => s.Title == "Nobody hits back"));
            Assert.Equal(!wiped, lesson.Steps.Any(s => s.Title == "They hit back"));
            seen.Add(wiped);
        }

        Assert.Equal(2, seen.Count);
    }

    [Fact]
    public void The_army_lesson_needs_notes()
    {
        var notes = new ArmyNotes([new Step("Yours", "Only you have this.", "Codex")], []);

        Assert.Equal("lesson", GetLesson.Build(new("army", null, null, null), new Scene(Army, new Random(1))).MustFail().Code);
        Assert.Single(GetLesson.Build(new("army", null, null, null), new Scene(Army with { Notes = notes }, new Random(1))).Must().Steps);
    }

    [Theory]
    [InlineData("shoot", "line-squad", "Long Rifle", "iron-walker", true)]
    [InlineData("shoot", "iron-walker", "Twin Cannon", "iron-walker", true)] // both armies may have one
    [InlineData("shoot", "iron-walker", "Fire Spout", "line-squad", true)] // rolls for its number of attacks
    [InlineData("shoot", "line-squad", "Boots and Blades", "iron-walker", false)] // melee weapons do not shoot
    [InlineData("shoot", "nobody", null, null, false)]
    [InlineData("shoot", null, null, "nobody", false)]
    [InlineData("fight", "champion", "Long Sword", "line-squad", true)]
    [InlineData("cooking", null, null, null, false)]
    public void The_player_chooses_who_attacks_whom(string id, string? unit, string? weapon, string? target, bool found)
    {
        var lesson = GetLesson.Build(new(id, unit, weapon, target), new Scene(Army, new Random(1)));

        if (!found) Assert.Equal(ErrorKind.NotFound, lesson.MustFail().Kind);
        else Assert.Equal(new GetLesson.Choice(id == "fight", unit!, weapon!, target!), lesson.Must().Choice);
    }

    [Fact]
    public void Blast_adds_dice_for_every_five_models_and_every_weapon()
    {
        var flamer = Army.Find("flame-squad")!;
        var weapon = flamer.Weapons[0];

        Assert.Equal(5 * (3 + 1), new Attack(flamer, weapon, Line).Dice);
        Assert.Equal(5 * 3, new Attack(flamer, weapon, Line with { Models = 4 }).Dice);
        Assert.Null(new Attack(flamer, weapon, Line).HitNeeded);
    }

    [Fact]
    public void Damage_left_over_from_one_model_is_lost()
    {
        var threeWounds = new Attack(Line, new Weapon("Test", 24, 2, 3, 4, 1, Damage: 2), Shield);

        Assert.Equal(2, threeWounds.ThroughPerModel); // 2 damage on 3 wounds: two of them for each model
        Assert.Equal((0, 1, 1, 2), (threeWounds.Fallen(1), threeWounds.Fallen(2), threeWounds.Fallen(3), threeWounds.Fallen(4)));
        Assert.Equal(5, threeWounds.Fallen(99));
    }

    [Fact]
    public void Each_roll_only_uses_the_dice_that_are_left()
    {
        var plain = new Attack(Line, Line.Weapons[0], Shield);

        for (var seed = 0; seed < 200; seed++)
        {
            var roll = plain.Roll(new Random(seed));

            Assert.Equal(plain.Dice, roll.Hit.Count);
            Assert.Equal(roll.Hit.Count(d => d >= 3), roll.Hits);
            Assert.Equal(roll.Hits, roll.Wound.Count);
            Assert.Equal(roll.Wound.Count(d => d >= plain.WoundNeeded), roll.Wounds);
            Assert.Equal(roll.Wounds, roll.Save.Count);
            Assert.Equal(roll.Save.Count(d => d < plain.SaveNeeded), roll.Through);
        }
    }

    [Fact]
    public void Sustained_hits_add_a_hit_for_each_six_and_twin_linked_rolls_failed_wounds_again()
    {
        var walker = Army.Find("iron-walker")!;
        var attack = new Attack(walker, walker.Weapons[0], Shield);

        for (var seed = 0; seed < 200; seed++)
        {
            var roll = attack.Roll(new Random(seed));

            Assert.Equal(roll.Hit.Count(d => d >= 3) + roll.Hit.Count(d => d == 6), roll.Hits);
            Assert.Equal(roll.Wound.Count(d => d < attack.WoundNeeded), roll.WoundAgain.Count);
            Assert.Equal(roll.Wound.Concat(roll.WoundAgain).Count(d => d >= attack.WoundNeeded), roll.Wounds);
        }
    }

    [Fact]
    public void The_average_is_close_to_many_real_rolls()
    {
        foreach (var attack in Army.Units.SelectMany(u => u.Weapons.Where(w => w.Later is null).Select(w => new Attack(u, w, Shield))))
        {
            var random = new Random(7);
            var measured = Enumerable.Range(0, 20_000).Average(_ => attack.RollAttacks(random).Roll(random).Through);

            Assert.InRange(measured, attack.Average() - 0.15, attack.Average() + 0.15);
        }
    }
}
