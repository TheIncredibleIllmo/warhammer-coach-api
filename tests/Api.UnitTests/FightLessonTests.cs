using Api.Common;
using Api.Features.Armies;
using Api.Features.Lessons;
using Xunit;

namespace Api.UnitTests;

public sealed class FightLessonTests
{
    [Fact]
    public void Consolidate_question_matches_whether_any_enemy_is_left()
    {
        HashSet<bool> seen = [];
        for (var seed = 0; seed < 200; seed++)
        {
            var english = GetLesson.Build(new("fight", null, null, null), new Scene(PracticeArmy.Army, new Random(seed))).Must();
            var hitBack = english.Steps.Any(s => s.Title == "They hit back");
            var nobody = english.Steps.Any(s => s.Title == "Nobody hits back");
            Assert.NotEqual(hitBack, nobody);
            Assert.StartsWith(hitBack ? "In another fight" : "The enemy is gone", english.Steps[^1].Ask!.Text);
            seen.Add(hitBack);

            var spanish = Helpers.In(Language.Spanish, () => GetLesson.Build(new("fight", null, null, null), new Scene(PracticeArmy.Army, new Random(seed))).Must());
            Assert.StartsWith(hitBack ? "En otro combate" : "El enemigo ya no está", spanish.Steps[^1].Ask!.Text);
        }

        Assert.Equal(2, seen.Count);
    }
}
