using Api.Common;
using Api.Data;
using Api.Features.Armies;
using Api.Features.Lessons;
using Api.Features.Opponents;
using Xunit;

namespace Api.UnitTests;

/// <summary>The lessons about attacks can be played against a unit of an enemy army.</summary>
public sealed class EnemyTargetTests
{
    private static Scene Stage(int seed) => new(PracticeArmy.Army, new Random(seed)) { Opponents = [PracticeOpponent.Opponent] };

    [Theory]
    [InlineData("shoot", "line-squad", "Long Rifle", "practice:tide-crew", "Tide Crew")]
    [InlineData("fight", "champion", "Long Sword", "practice:anchor-guard", "Anchor Guard")]
    public void An_enemy_unit_can_be_the_target(string id, string unit, string weapon, string target, string name)
    {
        for (var seed = 0; seed < 50; seed++)
        {
            var lesson = GetLesson.Build(new(id, unit, weapon, target), Stage(seed)).Must();

            Assert.Equal(new GetLesson.Choice(id == "fight", unit, weapon, target), lesson.Choice);
            Assert.Equal((target, name), (lesson.Cast[1].Id, lesson.Cast[1].Name));
            Assert.Equal(unit, lesson.Cast[0].Id);
        }
    }

    [Theory]
    [InlineData("practice:nobody")]
    [InlineData("nobody:tide-crew")]
    [InlineData("tide-crew")] // without its army it is no unit of the player
    [InlineData("practice:")]
    public void An_unknown_enemy_is_not_found(string target) =>
        Assert.Equal(ErrorKind.NotFound, GetLesson.Build(new("shoot", "line-squad", "Long Rifle", target), Stage(1)).MustFail().Kind);

    [Fact]
    public void An_enemy_never_attacks_as_the_players_unit() =>
        Assert.Equal(ErrorKind.NotFound, GetLesson.Build(new("fight", "practice:tide-crew", null, null), Stage(1)).MustFail().Kind);

    [Fact]
    public void Nothing_changes_for_a_player_who_chooses_nothing()
    {
        var with = GetLesson.Build(new("shoot", null, null, null), Stage(3)).Must();
        var without = GetLesson.Build(new("shoot", null, null, null), new Scene(PracticeArmy.Army, new Random(3))).Must();

        Assert.Equal(without.Choice, with.Choice);
        Assert.Equal(without.Steps.Select(s => s.Text), with.Steps.Select(s => s.Text));
    }

    [Fact]
    public void A_missing_enemy_is_named_as_the_enemy() =>
        Assert.Equal("target", GetLesson.Build(new("shoot", "line-squad", "Long Rifle", "practice:nobody"), Stage(1)).MustFail().Code);

    [Fact]
    public void A_whole_turn_resumes_only_against_the_enemy_it_was_saved_with()
    {
        var lesson = GetLesson.Build(new("play-turn", null, null, null), Stage(4)).Must();
        var saved = new LessonPlace { LessonId = "play-turn", Seed = 4, Steps = lesson.Steps.Count, Target = GetLesson.SavedTarget(lesson) };

        Assert.Equal(saved.Target, GetLesson.Resume(saved, Stage(4))?.Cast[2].Id);
        Assert.Null(GetLesson.Resume(saved, Stage(4) with { Opponents = [PracticeOpponent.Opponent with { Id = "other" }] }));
    }

    [Fact]
    public void A_saved_place_against_an_enemy_goes_on()
    {
        var steps = GetLesson.Build(new("shoot", "line-squad", "Long Rifle", "practice:tide-crew"), Stage(7)).Must().Steps.Count;
        var saved = new LessonPlace { LessonId = "shoot", Seed = 7, Steps = steps, Unit = "line-squad", Weapon = "Long Rifle", Target = "practice:tide-crew" };

        Assert.Equal("practice:tide-crew", GetLesson.Resume(saved, Stage(0))?.Choice?.Target);
        Assert.Null(GetLesson.Resume(saved, Stage(0) with { Opponents = [] }));
    }
}
