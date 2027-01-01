using Api.Features.Lessons;
using Xunit;

namespace Api.UnitTests;

public sealed class NearTests
{
    [Fact]
    public void The_answer_stands_among_its_neighbours_in_order() =>
        Assert.Equal(["3", "5", "7"], Say.Near(5, 7, 3));

    [Fact]
    public void A_number_is_offered_once() =>
        Assert.Equal(["4", "6"], Say.Near(4, 6, 4, 6));

    [Fact]
    public void A_number_below_zero_is_never_offered() =>
        Assert.Equal(["0", "1"], Say.Near(1, -1, 0));
}
