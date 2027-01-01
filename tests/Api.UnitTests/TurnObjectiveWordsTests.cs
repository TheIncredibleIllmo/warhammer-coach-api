using System.Text.RegularExpressions;
using Api.Common;
using Api.Features.Armies;
using Api.Features.Lessons;
using Api.Features.Lessons.Content;
using Api.Features.Opponents;
using Xunit;

namespace Api.UnitTests;

public sealed class TurnObjectiveWordsTests
{
    private static (Turn Turn, IReadOnlyList<Step> Steps) Play(int seed)
    {
        var scene = new Scene(PracticeArmy.Army, new Random(seed)) { Opponents = [PracticeOpponent.Opponent] };
        scene = scene with { Turn = Turn.Play(scene) };
        return (scene.Turn, [.. PlayTurnLesson.Steps(scene)]);
    }

    private static IEnumerable<(Turn Turn, IReadOnlyList<Step> Steps)> Plays(string language) =>
        Enumerable.Range(0, 400).Select(seed => Helpers.In(language, () => Play(seed)));

    [Theory]
    [InlineData(Language.English)]
    [InlineData(Language.Spanish)]
    public void End_explains_oc_in_label_text_and_help(string language)
    {
        var expectedLabel = language == Language.Spanish ? "Control de Objetivos (OC)" : "Objective Control (OC)";
        var expectedText = language == Language.Spanish
            ? "Suma el OC de las miniaturas que están en el objetivo. El total más alto lo controla."
            : "Add the OC of the models on an objective. The higher total controls it.";
        var expectedHelp = language == Language.Spanish
            ? "El total de OC más alto lo controla."
            : "The higher total of OC controls it.";

        Assert.All(Plays(language), play =>
        {
            var end = play.Steps[^1];
            Assert.Equal(3, end.Look.Count);
            Assert.All(end.Look, look => Assert.Equal(expectedLabel, look.Label));
            Assert.Contains(expectedText, end.Text);
            Assert.Contains(expectedHelp, end.Ask!.Help);
        });
    }

    [Theory]
    [InlineData(Language.English)]
    [InlineData(Language.Spanish)]
    public void Your_total_notes_multiply_to_the_value_shown(string language)
    {
        var plays = Plays(language).ToArray();
        var total = language == Language.Spanish ? "tu total" : "your total";
        var pattern = language == Language.Spanish
            ? @"^(\d+) miniaturas? × (\d+), tu total$"
            : @"^(\d+) models? × (\d+), your total$";

        Assert.Contains(plays, p => p.Turn.TookMiddle);
        Assert.Contains(plays, p => !p.Turn.TookMiddle);

        Assert.All(plays, play =>
        {
            var end = play.Steps[^1];
            foreach (var look in end.Look.Take(2))
            {
                var value = int.Parse(look.Value);
                if (value == 0)
                {
                    Assert.Equal(total, look.Means);
                    continue;
                }

                var match = Regex.Match(look.Means, pattern);
                Assert.True(match.Success, $"Unexpected note '{look.Means}' for value {value}.");
                Assert.Equal(value, int.Parse(match.Groups[1].Value) * int.Parse(match.Groups[2].Value));
            }
        });
    }

    [Theory]
    [InlineData(Language.English)]
    [InlineData(Language.Spanish)]
    public void Hit_back_table_has_no_applied_row(string language)
    {
        var plays = Plays(language).ToArray();
        var title = language == Language.Spanish ? "Te responden" : "They hit back";
        var hitBacks = plays
            .Select(p => p.Steps.FirstOrDefault(s => s.Title == title))
            .Where(s => s is not null)
            .ToArray();

        Assert.NotEmpty(hitBacks);
        Assert.All(hitBacks, step => Assert.All(step!.Table, row => Assert.False(row.Applies)));
    }
}
