using Api.Features.Armies;
using Api.Features.Lessons;
using Api.Features.Opponents;
using Xunit;

namespace Api.UnitTests;

public sealed class AtMostTests
{
    [Fact]
    public void The_step_limit_is_reached_and_never_exceeded()
    {
        var lesson = Lesson.For(PracticeArmy.Army).Single(l => l.Id == "play-turn");
        var atMost = Assert.IsType<int>(lesson.AtMost);
        var counts = Enumerable.Range(0, 400).Select(seed =>
        {
            var scene = new Scene(PracticeArmy.Army, new Random(seed)) { Opponents = [PracticeOpponent.Opponent] };
            return lesson.Steps(scene with { Turn = Turn.Play(scene) }).Count();
        }).ToArray();

        Assert.All(counts, count => Assert.True(count <= atMost, $"A turn has {count} steps, above the limit of {atMost}."));
        Assert.Contains(atMost, counts);
    }

    [Fact]
    public void Only_play_turn_has_a_step_limit()
    {
        var lesson = Assert.Single(Lesson.For(PracticeArmy.Army), l => l.AtMost is not null);

        Assert.Equal("play-turn", lesson.Id);
    }
}
