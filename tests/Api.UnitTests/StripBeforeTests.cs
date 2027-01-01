using Api.Features.Armies;
using Api.Features.Lessons;
using Api.Features.Lessons.Content;
using Api.Features.Opponents;
using Xunit;

namespace Api.UnitTests;

/// <summary>What the strip shows while the player still has to answer or roll.</summary>
public sealed class StripBeforeTests
{
    private static IEnumerable<(Turn Turn, IReadOnlyList<Step> Steps)> Plays => Enumerable.Range(0, 300).Select(seed =>
    {
        var scene = new Scene(PracticeArmy.Army, new Random(seed)) { Opponents = [PracticeOpponent.Opponent] };
        scene = scene with { Turn = Turn.Play(scene) };
        return (scene.Turn, (IReadOnlyList<Step>)[.. PlayTurnLesson.Steps(scene)]);
    });

    [Fact]
    public void Only_a_step_with_a_question_or_a_roll_has_one() => Assert.All(Plays, play => Assert.All(play.Steps, step =>
        Assert.Equal(step.Ask is not null || step.Roll is not null, step.StripBefore is not null)));

    [Fact]
    public void It_shows_the_places_of_the_step_before_so_nothing_is_given_away() => Assert.All(Plays, play =>
    {
        foreach (var (earlier, step) in play.Steps.Zip(play.Steps.Skip(1)).Where(pair => pair.Second.StripBefore is not null))
        {
            var before = step.StripBefore!;
            Assert.Equal(earlier.Strip!.Length, before.Length);
            Assert.Equal(earlier.Strip.Spots.Select(s => (s.Mark, s.Name, s.At, s.Gone)), before.Spots.Select(s => (s.Mark, s.Name, s.At, s.Gone)));
            Assert.All(before.Spots, s => Assert.Null(s.From));
        }
    });

    [Fact]
    public void It_measures_what_the_step_is_about() => Assert.All(Plays, play =>
    {
        var (turn, steps) = play;

        Assert.Equal(new Measure(Mark.Holder, Mark.NearObjective, turn.Walk), steps[1].StripBefore!.Measure);
        Assert.Equal(new Measure(Mark.Fighter, Mark.Enemy, turn.Gap), steps[2].StripBefore!.Measure);
        if (steps[3].StripBefore is { } shot) Assert.Equal(new Measure(Mark.Holder, Mark.Enemy, turn.Shooting.Attack.Weapon.Range * 3 / 4), shot.Measure);
        foreach (var step in steps.Where(s => s.Title is "How likely is the charge?" or "Roll the charge"))
        {
            Assert.Equal(new Measure(Mark.Fighter, Mark.Enemy, turn.Distance), step.StripBefore!.Measure);
        }
        Assert.Null(steps[^1].StripBefore!.Measure);
    });

    [Fact]
    public void A_charge_that_fails_still_shows_how_far_it_was() => Assert.All(Plays.Where(p => p.Turn.ChargeDice.Count > 0), play =>
    {
        var charge = play.Steps.Single(s => s.Title == "Roll the charge");
        Assert.Equal(play.Turn.Charged ? null : new Measure(Mark.Fighter, Mark.Enemy, play.Turn.Distance), charge.Strip!.Measure);
    });

    [Fact]
    public void The_measured_line_agrees_with_the_places() => Assert.All(Plays, play =>
    {
        foreach (var strip in play.Steps.Select(s => s.StripBefore).OfType<Strip>().Where(s => s.Measure is not null))
        {
            int At(Mark mark) => strip.Spots.Single(s => s.Mark == mark).At;
            Assert.Equal(strip.Measure!.Inches, At(strip.Measure.To) - At(strip.Measure.From));
        }
    });
}
