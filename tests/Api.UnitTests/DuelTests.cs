using Api.Features.Training;
using Api.Features.Training.Decks;
using Xunit;
using static Api.Features.Training.Decks.SaveDeck;

namespace Api.UnitTests;

public sealed class DuelTests
{
    [Fact]
    public void Average_multiplies_the_chances_of_each_step()
    {
        // 12 attacks x 4/6 hit x 3/6 wound x 4/6 failed save = 2.67
        var duel = new Duel("test", 12, 3, 4, 4, new SaveProfile(3, 2, null));

        Assert.Equal(2.7, duel.Average());
    }

    [Fact]
    public void Every_wound_gets_through_when_no_save_is_possible()
    {
        // 6 attacks x 3/6 hit x 5/6 wound = 2.5
        var duel = new Duel("test", 6, 4, 8, 4, new SaveProfile(5, 3, null));

        var roll = duel.Roll(new Random(1));

        Assert.Equal(2.5, duel.Average());
        Assert.Empty(roll.Save);
        Assert.Equal(roll.Wound.Count(d => d >= 2), roll.Through);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Each_step_rolls_only_what_passed_the_one_before(int seed)
    {
        foreach (var duel in Duel.All.Values)
        {
            var roll = duel.Roll(new Random(seed));
            var hits = roll.Hit.Count(d => d >= HitDeck.Needed(duel.Skill, cover: false));
            var wounds = roll.Wound.Count(d => d >= WoundDeck.Needed(duel.Strength, duel.Toughness));
            var through = Needed(duel.Save) is { } needed ? roll.Save.Count(d => d < needed) : wounds;

            Assert.Equal(duel.Attacks, roll.Hit.Count);
            Assert.Equal(hits, roll.Wound.Count);
            Assert.Equal(Needed(duel.Save) is null ? 0 : wounds, roll.Save.Count);
            Assert.Equal(through, roll.Through);
        }
    }
}
