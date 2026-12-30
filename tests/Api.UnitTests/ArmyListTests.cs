using Api.Features.Armies;
using Xunit;

namespace Api.UnitTests;

/// <summary>The format of the official app, with invented units.</summary>
public sealed class ArmyListTests
{
    private const string Export = """
        Tea time (980 Points)

        Test Faction
        Test Force and Other Force (2 Detachment Points)
        Take and Hold
        Incursion (1,000 Points)

        CHARACTERS

        Test Boss in Plate (110 Points)
          • Warlord
          • 1x Test Gun
          • Enhancements: Test Honor

        BATTLELINE

        Test Squad (80 Points)
          • 4x Test Trooper
             ◦ 4x Test Gun
          • 1x Test Sergeant
             ◦ 1x Test Gun

        Test Squad (80 Points)
          • 5x Test Trooper
             ◦ 5x Test Gun

        Exported with App Version: v1.2.3 (45), Data Version: v678
        """;

    [Fact]
    public void Reads_every_unit_with_its_points()
    {
        var list = ArmyListReader.ReadList(Export)!;

        Assert.Equal(("Tea time", 980, 1000, "Test Force and Other Force"), (list.Name, list.Points, list.Limit, list.Detachments));
        Assert.Equal([new("Test Boss in Plate", 110), new("Test Squad", 80), new("Test Squad", 80)], list.Units);
    }

    [Theory]
    [InlineData("My list (500 Points)\r\n\r\nTest Squad (80 Points)\r\n  • 5x Test Gun\r\n", 500)] // from Windows
    [InlineData("+++ My list (500 points) +++\nTest Squad (80 points)", 500)]
    public void Small_differences_do_no_harm(string text, int points)
    {
        var list = ArmyListReader.ReadList(text)!;

        Assert.Equal((points, null, null), (list.Points, list.Limit, list.Detachments));
        Assert.Equal([new("Test Squad", 80)], list.Units);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Dear diary, today I painted.")]
    [InlineData("My list (500 Points)")]
    [InlineData("My list (500 Points)\nIncursion (1,000 Points)")]
    [InlineData("My list (99999999999999999999 Points)\nTest Squad (99999999999999999999 Points)")]
    public void A_text_without_units_is_no_list(string text) => Assert.Null(ArmyListReader.ReadList(text));
}
