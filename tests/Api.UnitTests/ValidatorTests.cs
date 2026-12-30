using Api.Features.Players;
using Api.Features.Training;
using Xunit;

namespace Api.UnitTests;

public sealed class ValidatorTests
{
    [Theory]
    [InlineData("", "custodes", 10)]
    [InlineData("Ana", "unknown", 10)]
    [InlineData("Ana", "custodes", 4)]
    [InlineData("Ana", "custodes", 31)]
    public void Rejects_an_invalid_player(string callsign, string faction, int cards) =>
        Assert.False(new SavePlayer.Validator().Validate(new SavePlayer.Request(callsign, faction, cards)).IsValid);

    [Theory]
    [InlineData(null, 10, true)]
    [InlineData("wound", 30, true)]
    [InlineData("cooking", 10, false)]
    [InlineData("wound", 0, false)]
    public void Session_needs_a_known_skill_and_a_sane_size(string? skill, int size, bool valid) =>
        Assert.Equal(valid, new StartSession.Validator().Validate(new StartSession.Request(skill, size)).IsValid);
}
