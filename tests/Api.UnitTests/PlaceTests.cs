using Api.Features.Lessons;
using Xunit;

namespace Api.UnitTests;

public sealed class PlaceTests
{
    private static readonly Step Read = new("Read", "x", "01.01");
    private static readonly Step Decide = Read with { Ask = new("?", ["A", "B"], "A", "x") };
    private static readonly Step Throw = Read with { Roll = new(true, [3], 3, "x") };
    private static readonly IReadOnlyList<Step> Steps = [Read, Decide, Throw, Read];

    [Theory]
    [InlineData(0, "", "", true)]
    [InlineData(1, "", "", true)]
    [InlineData(1, "-1,1", "", true)]
    [InlineData(2, "-1,0", "", true)]
    [InlineData(3, "-1,0", "2", true)]
    [InlineData(-1, "", "", false)] // no such step
    [InlineData(4, "-1,0", "2", false)]
    [InlineData(2, "", "", false)] // step 1 was never answered
    [InlineData(2, "-1,-1", "", false)]
    [InlineData(3, "-1,0", "", false)] // step 2 was never rolled
    [InlineData(1, "-1,2", "", false)] // no such option
    [InlineData(1, "0", "", false)] // step 0 asks nothing
    [InlineData(1, "-1,-2", "", false)]
    [InlineData(1, "", "1", false)] // step 1 rolls nothing
    [InlineData(3, "-1,0,-1,-1,-1", "2", false)] // more picks than steps
    [InlineData(0, "-1,0", "2", true)] // went back, and the later answers stay
    [InlineData(0, "", "2", false)] // rolled at step 2 without the answer of step 1
    public void A_place_fits_only_a_lesson_it_could_come_from(int step, string picks, string rolled, bool fits)
    {
        static int[] Numbers(string text) => [.. text.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse)];

        Assert.Equal(fits, new Place(1, step, Numbers(picks)) { Rolled = Numbers(rolled) }.Fits(Steps));
    }

    [Fact]
    public void No_place_fits_an_empty_lesson() => Assert.False(Place.Start(1).Fits([]));
}
