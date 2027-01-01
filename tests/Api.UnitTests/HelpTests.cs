using Api.Features.Armies;
using Api.Features.Lessons;
using Xunit;

namespace Api.UnitTests;

/// <summary>Every question explains how to work it out, and never gives the answer away.</summary>
public sealed class HelpTests
{
    public static TheoryData<string> Ids => [.. Lesson.For(PracticeArmy.Army).Select(l => l.Id)];

    [Theory]
    [MemberData(nameof(Ids))]
    public void Every_question_has_help(string id)
    {
        foreach (var language in Helpers.Languages)
        {
            var steps = Helpers.In(language, () => Enumerable.Range(0, 60)
                .SelectMany(seed => GetLesson.Build(new(id, null, null, null), new Scene(PracticeArmy.Army, new Random(seed))).Must().Steps)
                .ToList());

            Assert.All(steps.Where(s => s.Ask is not null), step =>
            {
                var (ask, help) = (step.Ask!, step.Ask!.Help);
                Assert.True(help is { Length: >= 30 and <= 260 }, $"{step.Title}: {help}");
                Assert.NotEqual(ask.Why, help);
                // Short answers such as "3+" and "Yes" also turn up in honest explanations. A whole sentence does not.
                if (ask.Answer.Length > 8) Assert.DoesNotContain(ask.Answer, help, StringComparison.OrdinalIgnoreCase);
            });
        }
    }

    [Theory]
    [InlineData("setup", Picture.Deployment)]
    [InlineData("move", Picture.Sight)]
    [InlineData("move", Picture.Coherency)]
    [InlineData("move", Picture.Engagement)]
    [InlineData("move", Picture.Cover)]
    [InlineData("move", Picture.Hidden)]
    [InlineData("move", Picture.Walls)]
    [InlineData("first-turn", Picture.Hidden)]
    [InlineData("charge", Picture.Charge)]
    [InlineData("objective", Picture.Objective)]
    public void Some_steps_show_the_table(string id, Picture picture) =>
        Assert.Contains(GetLesson.Build(new(id, null, null, null), new Scene(PracticeArmy.Army, new Random(1))).Must().Steps, s => s.Picture == picture);

    [Theory]
    [InlineData(Picture.Walls, "No")]
    [InlineData(Picture.Hidden, "No")]
    [InlineData(Picture.Cover, "5+")]
    public void A_ruin_question_has_the_right_answer(Picture picture, string answer)
    {
        var steps = GetLesson.Build(new("move", null, null, null), new Scene(PracticeArmy.Army, new Random(1))).Must().Steps;

        Assert.Equal(answer, Assert.Single(steps, s => s.Picture == picture).Ask?.Answer);
    }
}
