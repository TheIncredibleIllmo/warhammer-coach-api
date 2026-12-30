using Api.Features.Training;
using Api.Features.Training.Decks;
using Xunit;
using static Api.Features.Training.Decks.ControlDeck;
using static Api.Features.Training.Decks.SaveDeck;

namespace Api.UnitTests;

public sealed class DeckTests
{
    [Theory]
    [InlineData(8, 4, 2)]
    [InlineData(5, 4, 3)]
    [InlineData(4, 4, 4)]
    [InlineData(4, 5, 5)]
    [InlineData(5, 9, 5)]
    [InlineData(5, 10, 6)]
    public void Wound_roll_compares_strength_to_toughness(int strength, int toughness, int expected) =>
        Assert.Equal(expected, WoundDeck.Needed(strength, toughness));

    [Theory]
    [InlineData(3, false, 3)]
    [InlineData(3, true, 4)]
    [InlineData(6, true, 6)]
    public void Cover_worsens_the_hit_roll_but_a_six_still_hits(int skill, bool cover, int expected) =>
        Assert.Equal(expected, HitDeck.Needed(skill, cover));

    [Theory]
    [InlineData(3, 1, null, 4)]
    [InlineData(3, 4, null, null)]
    [InlineData(2, 1, 4, 3)]
    [InlineData(2, 4, 4, 4)]
    [InlineData(6, 3, 5, 5)]
    public void Save_uses_the_better_of_armour_and_invulnerable(int save, int ap, int? invulnerable, int? expected) =>
        Assert.Equal(expected, SaveDeck.Needed(new SaveProfile(save, ap, invulnerable)));

    [Fact]
    public void Battle_shocked_units_do_not_hold_objectives()
    {
        var standoff = new Standoff(new Force(10, 2, Shocked: true), new Force(1, 1));

        Assert.Equal("Opponent", ControlDeck.Winner(standoff));
    }

    [Fact]
    public void Equal_control_belongs_to_nobody() =>
        Assert.Equal("Nobody", ControlDeck.Winner(new Standoff(new Force(5, 1), new Force(5, 1))));

    [Fact]
    public void Every_card_can_be_answered_and_belongs_to_a_known_skill()
    {
        var skills = Skill.All.Select(s => s.Id).ToHashSet();

        Assert.All(CardLibrary.Cards.Values, card =>
        {
            Assert.Contains(card.Answer, card.Options);
            Assert.Equal(card.Options.Count, card.Options.Distinct().Count());
            Assert.Contains(card.Skill, skills);
            Assert.True(card.Key.Length <= 60);
        });
    }
}
