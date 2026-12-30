using Api.Features.Armies;
using Api.Features.Players;
using Api.Features.Training;
using Xunit;

namespace Api.UnitTests;

public sealed class ValidatorTests
{
    [Theory]
    [InlineData("", "custodes", 10)]
    [InlineData("   ", "custodes", 10)]
    [InlineData("Ana", "unknown", 10)]
    [InlineData("Ana", "custodes", 4)]
    [InlineData("Ana", "custodes", 31)]
    public void Rejects_an_invalid_player(string callsign, string faction, int cards) =>
        Assert.False(new SavePlayer.Validator().Validate(new SavePlayer.Request(callsign, faction, cards)).IsValid);

    [Theory]
    [InlineData("A list", true)]
    [InlineData(" ", false)]
    [InlineData("A list\0", false)]
    public void A_list_is_text_the_database_can_store(string text, bool valid) =>
        Assert.Equal(valid, new SaveArmyList.Validator().Validate(new SaveArmyList.Request(text)).IsValid);

    [Theory]
    [InlineData(null, 10, true)]
    [InlineData("wound", 30, true)]
    [InlineData("cooking", 10, false)]
    [InlineData("wound", 5, true)]
    [InlineData("wound", 4, false)]
    [InlineData("wound", 31, false)]
    public void Session_needs_a_known_skill_and_a_sane_size(string? skill, int size, bool valid) =>
        Assert.Equal(valid, new StartSession.Validator().Validate(new StartSession.Request(skill, size)).IsValid);

    [Theory]
    [InlineData("wound-4-4", "4+", true)]
    [InlineData("wound-4-4", "7+", false)]
    [InlineData("wound-4-4", "", false)]
    [InlineData("nope", "4+", true)] // passes here, and is a 404 afterwards
    [InlineData("", "4+", false)]
    [InlineData(null, "4+", false)]
    public void Answer_must_be_an_option_of_the_card(string? card, string choice, bool valid) =>
        Assert.Equal(valid, new AnswerCard.Validator().Validate(new AnswerCard.Request(card!, choice)).IsValid);
}
