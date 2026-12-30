using Api.Data;
using Api.Features.Training;
using Xunit;

namespace Api.UnitTests;

public sealed class MemoryTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Correct_answers_push_the_card_further_away()
    {
        var record = new CardRecord { CardKey = "wound-4-4" };

        record.Answer(correct: true, Now);
        Assert.Equal(Now.AddMinutes(10), record.DueAt);

        record.Answer(correct: true, Now);
        Assert.Equal(Now.AddDays(1), record.DueAt);
    }

    [Fact]
    public void A_miss_brings_the_card_straight_back()
    {
        var record = new CardRecord { CardKey = "wound-4-4", Box = 4 };

        record.Answer(correct: false, Now);

        Assert.Equal((0, 1, Now), (record.Box, record.Misses, record.DueAt));
    }

    [Fact]
    public void The_top_box_is_the_limit()
    {
        var record = new CardRecord { CardKey = "wound-4-4", Box = CardRecord.TopBox };

        record.Answer(correct: true, Now);

        Assert.Equal(CardRecord.TopBox, record.Box);
    }

    [Fact]
    public void Streaks_raise_xp_and_a_miss_resets_the_streak()
    {
        var player = new Player { Callsign = "Recruit", Faction = "custodes" };

        Assert.Equal(11, player.Score(correct: true));
        Assert.Equal(12, player.Score(correct: true));
        Assert.Equal(2, player.Score(correct: false));
        Assert.Equal((0, 2, 25), (player.Streak, player.BestStreak, player.Xp));
    }

    [Theory]
    [InlineData(1000)]
    [InlineData(2000)]
    public void Knowing_every_card_fields_the_full_army(int goal)
    {
        var memories = CardLibrary.Cards.Keys.Select(k => new CardMemory(k, CardRecord.TopBox, 0, Now)).ToList();

        Assert.Equal(goal, GetProgress.ArmyPoints(memories, goal));
        Assert.Equal(0, GetProgress.ArmyPoints([], goal));
    }
}
