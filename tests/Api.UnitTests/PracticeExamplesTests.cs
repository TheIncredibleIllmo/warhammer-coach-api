using Api.Features.Armies;
using Xunit;

namespace Api.UnitTests;

public sealed class PracticeExamplesTests
{
    [Fact]
    public void Every_core_ability_of_the_practice_army_has_an_example_in_both_languages()
    {
        foreach (var language in Helpers.Languages)
        {
            Helpers.In(language, () =>
            {
                foreach (var unit in PracticeArmy.Army.Units)
                {
                    var guide = UnitGuide.For(PracticeArmy.Army, unit.Id).Must();
                    Assert.All(guide.Explained.Where(e => e.Rule is not null), e => Assert.NotNull(e.Example));
                }
                return true;
            });
        }
    }
}
