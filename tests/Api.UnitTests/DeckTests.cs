using Api.Features.Lessons;
using Api.Features.Stratagems;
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
            Assert.All(card.Options, option => Assert.InRange(option.Length, 1, AnswerCard.LongestOption));
        });
    }

    [Fact]
    public void Every_skill_has_cards_help_and_a_lesson()
    {
        var lessons = Lesson.All.Select(l => l.Id).ToHashSet();

        Assert.All(Skill.All, skill =>
        {
            Assert.Contains(CardLibrary.Cards.Values, c => c.Skill == skill.Id);
            Assert.NotEmpty(skill.Help);
            Assert.Contains(skill.Lesson, lessons);
        });
    }

    [Theory]
    [InlineData(MoveDeck.Kind.Normal, null, 6)]
    [InlineData(MoveDeck.Kind.Advance, 4, 10)]
    [InlineData(MoveDeck.Kind.Fall, null, 6)]
    [InlineData(MoveDeck.Kind.Remain, null, 0)]
    public void Only_an_advance_adds_a_die_to_the_move(MoveDeck.Kind kind, int? roll, int expected) =>
        Assert.Equal(expected, MoveDeck.Reach(new MoveDeck.Order(6, kind, roll)));

    [Theory]
    [InlineData(2, 9, true)]
    [InlineData(2.1, 9, false)]
    [InlineData(2, 9.1, false)]
    public void Coherency_needs_a_mate_close_by_and_nobody_too_far(double nearest, double farthest, bool expected) =>
        Assert.Equal(expected, MoveDeck.InCoherency(new MoveDeck.Spacing(nearest, farthest)));

    [Theory]
    [InlineData(2, true)]
    [InlineData(2.1, false)]
    public void Engagement_reaches_two_inches(double gap, bool expected) => Assert.Equal(expected, MoveDeck.Engaged(gap));

    [Theory]
    [InlineData(2, 100)]
    [InlineData(7, 58)]
    [InlineData(9, 28)]
    [InlineData(12, 3)]
    [InlineData(13, 0)]
    public void Charge_odds_count_the_36_ways_two_dice_can_fall(int needed, int percent) =>
        Assert.Equal(percent, ChargeDeck.Odds(needed));

    [Fact]
    public void A_charge_must_cover_the_whole_gap() => Assert.Equal(6, ChargeDeck.Needed(5.5));

    [Theory]
    [InlineData(6, 18, true)]
    [InlineData(6, 19, false)]
    public void A_threat_is_the_move_plus_the_longest_charge(int move, int distance, bool expected) =>
        Assert.Equal(expected, OpeningDeck.CanReach(new OpeningDeck.Threat(move, distance)));

    [Fact]
    public void Only_one_stratagem_fits_each_moment()
    {
        var byName = Stratagem.All.ToDictionary(s => s.Name);

        Assert.All(CardLibrary.Cards.Values.Where(c => c.Key.StartsWith("stratagem-moment-", StringComparison.Ordinal)), card =>
        {
            Assert.Equal(3, card.Options.Count);
            Assert.All(card.Options.Where(o => o != card.Answer), wrong =>
            {
                Assert.NotEqual(byName[card.Answer].Phase, byName[wrong].Phase);
                Assert.NotEqual("Any", byName[wrong].Phase);
            });
        });
    }
}
