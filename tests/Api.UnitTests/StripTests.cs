using Api.Features.Armies;
using Api.Features.Lessons;
using Api.Features.Lessons.Content;
using Api.Features.Opponents;
using Xunit;

namespace Api.UnitTests;

public sealed class StripTests
{
    private static IEnumerable<(Turn Turn, IReadOnlyList<Step> Steps)> Plays => Enumerable.Range(0, 300).Select(seed =>
    {
        var scene = new Scene(PracticeArmy.Army, new Random(seed)) { Opponents = [PracticeOpponent.Opponent] };
        scene = scene with { Turn = Turn.Play(scene) };
        return (scene.Turn, (IReadOnlyList<Step>)[.. PlayTurnLesson.Steps(scene)]);
    });

    private static Spot Of(Step step, Mark mark) => step.Strip!.Spots.Single(s => s.Mark == mark);

    private static int Between(Step step, Mark from, Mark to) => Of(step, to).At - Of(step, from).At;

    [Fact]
    public void Every_step_shows_all_five_marks_inside_the_strip() => Assert.All(Plays, play => Assert.All(play.Steps, step =>
    {
        Assert.Equal(Enum.GetValues<Mark>(), step.Strip!.Spots.Select(s => s.Mark).Order());
        Assert.All(step.Strip.Spots, s => Assert.InRange(s.At, 0, step.Strip.Length));
        Assert.All(step.Strip.Spots, s => Assert.InRange(s.From ?? 0, 0, step.Strip.Length));
        Assert.Equal(play.Steps[0].Strip!.Length, step.Strip.Length);
        Assert.Equal(play.Turn.Enemy.Name, Of(step, Mark.Enemy).Name);
    }));

    [Fact]
    public void The_places_agree_with_the_numbers_of_the_steps() => Assert.All(Plays, play =>
    {
        var (turn, steps) = play;

        Assert.Equal(turn.Walk, Between(steps[0], Mark.Holder, Mark.NearObjective));
        Assert.Equal(turn.Gap, Between(steps[0], Mark.Fighter, Mark.Enemy));
        Assert.Equal(turn.Gap, Between(steps[1], Mark.Fighter, Mark.Enemy));
        Assert.Equal(0, Between(steps[1], Mark.Holder, Mark.NearObjective));
        Assert.Equal(turn.Distance, Between(steps[2], Mark.Fighter, Mark.Enemy));
        Assert.Equal(turn.Shooting.Attack.Weapon.Range * 3 / 4, Between(steps[3], Mark.Holder, Mark.Enemy));
        Assert.Equal(2, Between(steps[0], Mark.Enemy, Mark.MiddleObjective));
        if (turn.Charged) Assert.Equal(0, Between(steps.First(s => s.Title == "Roll the charge"), Mark.Fighter, Mark.Enemy));
        else Assert.Equal(turn.Distance, Between(steps[^1], Mark.Fighter, Mark.Enemy));
        Assert.Equal(turn.TookMiddle ? 0 : turn.Charged ? 2 : turn.Distance + 2, Between(steps[^1], Mark.Fighter, Mark.MiddleObjective));
    });

    [Fact]
    public void A_mark_that_moved_shows_where_it_stood_in_that_step_only() => Assert.All(Plays, play =>
    {
        var (turn, steps) = play;
        string[] moves = [.. steps.SelectMany(s => s.Strip!.Spots.Where(p => p.From is not null).Select(p => $"{s.Title}: {p.Mark} {p.At - p.From}"))];

        List<string> expected = [$"Take your objective: Holder {turn.Walk}", $"Move up: Fighter {turn.Fighter.Stats.Move}"];
        if (turn.Charged) expected.Add($"Roll the charge: Fighter {turn.Distance}");
        if (turn.TookMiddle) expected.Add("Nobody hits back: Fighter 2");
        Assert.Equal(expected, moves);
    });

    [Fact]
    public void The_measured_line_is_the_distance_of_the_step() => Assert.All(Plays, play =>
    {
        foreach (var step in play.Steps)
        {
            if (step.Strip!.Measure is not { } measure) continue;
            Assert.Equal(measure.Inches, Between(step, measure.From, measure.To));
        }

        Assert.Equal((Mark.Fighter, Mark.Enemy), Ends(play.Steps[0]));
        Assert.Null(play.Steps[1].Strip!.Measure);
        Assert.Equal((Mark.Fighter, Mark.Enemy), Ends(play.Steps[2]));
        Assert.Equal((Mark.Holder, Mark.Enemy), Ends(play.Steps[3]));
        if (play.Steps.FirstOrDefault(s => s.Title == "How likely is the charge?") is { } risk) Assert.Equal((Mark.Fighter, Mark.Enemy), Ends(risk));
        Assert.Null(play.Steps[^1].Strip!.Measure);

        static (Mark, Mark) Ends(Step step) => (step.Strip!.Measure!.From, step.Strip.Measure.To);
    });

    [Fact]
    public void The_enemy_is_gone_from_the_step_that_removed_it() => Assert.All(Plays, play =>
    {
        var (turn, steps) = play;

        Assert.All(steps, step => Assert.Equal(step.Fallen == turn.Enemy.Models, Of(step, Mark.Enemy).Gone));
    });

    [Fact]
    public void Other_lessons_have_no_strip() =>
        Assert.All(Lesson.For(PracticeArmy.Army).Where(l => !l.WholeTurn), lesson => Assert.All(
            GetLesson.Build(new(lesson.Id, null, null, null), new Scene(PracticeArmy.Army, new Random(1))).Must().Steps, s => Assert.Null(s.Strip)));
}
