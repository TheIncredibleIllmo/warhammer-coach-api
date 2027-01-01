using System.Text.RegularExpressions;
using Api.Common;
using Api.Features.Armies;
using Api.Features.Lessons;
using Api.Features.Lessons.Content;
using Api.Features.Opponents;
using Xunit;

namespace Api.UnitTests;

public sealed class PlayTurnTests
{
    private const string Hit = "Roll 1 of 3: to hit";
    private const string Save = "Roll 3 of 3: the save";

    private static (Turn Turn, IReadOnlyList<Step> Steps) Play(int seed)
    {
        var scene = new Scene(PracticeArmy.Army, new Random(seed)) { Opponents = [PracticeOpponent.Opponent] };
        scene = scene with { Turn = Turn.Play(scene) };
        return (scene.Turn, [.. PlayTurnLesson.Steps(scene)]);
    }

    private static IEnumerable<(Turn Turn, IReadOnlyList<Step> Steps)> Plays => Enumerable.Range(0, 400).Select(Play);

    [Fact]
    public void The_phases_come_in_order_and_never_more_than_13_steps() => Assert.All(Plays, play =>
    {
        var (turn, steps) = play;
        string[] titles = [.. steps.Select(s => s.Title)];

        Assert.InRange(steps.Count, 6, 13);
        Assert.Equal(["The table", "Take your objective", "Move up", Hit], titles.Take(4));
        Assert.Equal("End of your turn", titles[^1]);
        Assert.Equal(turn.ChargeDice.Count > 0, titles.Contains("How likely is the charge?"));
        Assert.Equal(turn.ChargeDice.Count > 0, titles.Contains("Roll the charge"));
        Assert.Equal(turn.ChargeDice.Count == 0, titles.Contains("Nobody left to charge"));
        Assert.Equal(turn.Fight is null ? 1 : 2, titles.Count(t => t == Hit));
        Assert.Equal(turn.Answer is not null, titles.Contains("They hit back"));
        Assert.Equal(turn.TookMiddle, titles.Contains("Nobody hits back"));
    });

    [Fact]
    public void Only_four_questions_and_none_inside_an_attack() => Assert.All(Plays, play =>
    {
        string[] asked = [.. play.Steps.Where(s => s.Ask is not null).Select(s => s.Title)];

        Assert.Equal(play.Turn.ChargeDice.Count > 0
            ? ["Take your objective", "Move up", "How likely is the charge?", "End of your turn"]
            : ["Take your objective", "Move up", "End of your turn"], asked);
        Assert.All(play.Steps.Where(s => s.Ask is not null), s => Assert.False(string.IsNullOrWhiteSpace(s.Ask!.Help)));
    });

    [Fact]
    public void The_answers_follow_from_the_turn() => Assert.All(Plays, play =>
    {
        var (turn, steps) = play;

        Assert.Equal("Normal move", steps[1].Ask!.Answer);
        Assert.Equal($"{turn.Distance}\"", steps[2].Ask!.Answer);
        Assert.Equal(turn.TookMiddle ? "You" : "Nobody", steps[^1].Ask!.Answer);
        if (steps.FirstOrDefault(s => s.Title == "How likely is the charge?") is { } risk)
        {
            Assert.Equal(turn.Distance <= 7 ? "Yes" : "No", risk.Ask!.Answer);
        }
    });

    [Fact]
    public void The_dice_on_the_screen_are_the_dice_of_the_turn() => Assert.All(Plays, play =>
    {
        var (turn, steps) = play;
        Clash[] clashes = turn.Fight is { } fight ? [turn.Shooting, fight] : [turn.Shooting];

        Assert.Equal(clashes.Select(c => c.Roll.Hit), steps.Where(s => s.Title == Hit).Select(s => s.Roll!.Dice));
        if (steps.FirstOrDefault(s => s.Title == "Roll the charge") is { } charge)
        {
            Assert.Equal(turn.ChargeDice, charge.Roll!.Dice);
            Assert.Equal(turn.Distance, charge.Roll.Target);
            Assert.True(charge.Roll.Together);
        }
    });

    [Fact]
    public void Losses_add_up_over_the_whole_turn() => Assert.All(Plays, play =>
    {
        var (turn, steps) = play;

        Assert.Equal(turn.Fallen, steps.Max(s => s.Fallen ?? 0));
        Assert.Equal(turn.Fallen, steps[^1].Fallen);
        foreach (var save in steps.Where(s => s.Title == Save))
        {
            // Only after the roll: before it, the numbers would give the result away.
            Assert.Empty(save.Table);
            Assert.Contains("Models removed:", save.Roll?.Result ?? save.Tip);
        }
        var last = steps.LastOrDefault(s => s.Title == Save);
        if (last is not null && turn.Fight is null) Assert.Contains($"Models left: {turn.EnemyLeft}.", last.Roll?.Result ?? last.Tip);
    });

    [Fact]
    public void An_attack_that_does_nothing_ends_early_and_says_so()
    {
        var (_, steps) = Plays.First(p => p.Turn.Shooting.Roll.Hits == 0 || p.Turn.Shooting.Roll.Wounds == 0);

        Assert.DoesNotContain(steps.Take(6), s => s.Title == Save);
        Assert.Contains(steps, s => s.Tip is { } tip && tip.Contains("the turn goes on", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void The_last_words_fit_what_happened()
    {
        var words = Plays.Select(p => (p.Turn, p.Steps[^1].Tip)).ToArray();

        Assert.All(words, w => Assert.False(string.IsNullOrWhiteSpace(w.Tip)));
        Assert.Contains("too short", words.First(w => w.Turn.ChargeDice.Count > 0 && !w.Turn.Charged).Tip);
        Assert.Contains("hit back", words.First(w => w.Turn.Answer is not null).Tip);
        Assert.Contains("middle objective", words.First(w => w.Turn.TookMiddle).Tip);
    }

    [Fact]
    public void The_last_words_never_claim_what_did_not_happen() => Assert.All(Plays, play =>
    {
        var (turn, tip) = (play.Turn, play.Steps[^1].Tip!);

        if (turn.Answer is not null) Assert.Equal(turn.Fallen > 0, tip.Contains("only"));
        if (turn.Answer is not null && turn.Fallen == 0) Assert.Contains($"all {turn.EnemyLeft}", tip);
    });

    [Fact]
    public void The_last_step_shows_the_turn_in_one_table() => Assert.All(Plays, play =>
    {
        var (turn, last) = (play.Turn, play.Steps[^1]);

        Assert.Equal((string[])["Movement", "Shooting", "Charge", "Fight", .. play.Turn.Answer is null ? Array.Empty<string>() : ["They hit back"]], last.Table.Select(r => r.When));
        Assert.Equal($"{turn.Gap}\" → {turn.Distance}\" to the enemy", last.Table[0].Result);
        Assert.Equal($"{turn.Enemy.Models} → {turn.Shooting.Left} {(turn.Shooting.Left == 1 ? "model" : "models")}", last.Table[1].Result);
    });

    [Fact]
    public void Your_own_losses_count_from_the_moment_they_hit_back() => Assert.All(Plays, play =>
    {
        var (turn, steps) = play;

        Assert.Equal(turn.Answer?.Fallen ?? 0, steps.Max(s => s.Lost ?? 0));
        if (turn.Answer is null) return;
        var back = steps.Single(s => s.Title == "They hit back");
        Assert.Equal(turn.Answer.Fallen, back.Lost);
        Assert.Equal(turn.Answer.Roll.Through > 0 && turn.Answer.Fallen == 0, back.Tip is not null);
    });

    [Fact]
    public void It_says_how_big_the_enemy_squad_was()
    {
        Assert.All(Plays, play => Assert.Equal(play.Turn.Enemy.Models < play.Turn.Squad, FirstLook(play.Turn).StartsWith($"down from {play.Turn.Squad},")));
        var whole = Plays.First().Turn;
        Assert.StartsWith("in the open", FirstLook(whole with { Squad = whole.Enemy.Models }));

        static string FirstLook(Turn turn) =>
            PlayTurnLesson.Steps(new Scene(PracticeArmy.Army, new Random(1)) { Turn = turn }).First().Look[2].Means;
    }

    [Fact]
    public void Both_languages_have_the_same_turn()
    {
        for (var seed = 0; seed < 60; seed++)
        {
            var english = Play(seed).Steps;
            var spanish = Helpers.In(Language.Spanish, () => Play(seed).Steps);

            Assert.Equal(english.Select(Shape), spanish.Select(Shape));
            Assert.All(english.Zip(spanish), pair => Assert.NotEqual(pair.First.Text, pair.Second.Text));
            Assert.All(english.Zip(spanish), pair => Assert.Equal(Numbers(pair.First.Tip), Numbers(pair.Second.Tip)));
        }

        static string Shape(Step s) =>
            $"{s.Rule}|{s.Fallen}|{s.Look.Count}|{s.Table.Count}|{string.Join(",", s.Roll?.Dice ?? [])}|{s.Ask?.Options.ToList().IndexOf(s.Ask.Answer)}";

        static string Numbers(string? text) => string.Join(" ", Regex.Matches(text ?? "", @"\d+").Select(m => m.Value));
    }

    [Fact]
    public void The_table_shows_your_fighter_on_your_side()
    {
        var scene = new Scene(PracticeArmy.Army, new Random(3)) { Opponents = [PracticeOpponent.Opponent] };
        var lesson = GetLesson.Build(new("play-turn", null, null, null), scene).Must();

        Assert.Equal(3, lesson.Cast.Count);
        // By its name alone: that is how the app finds the number to light on its card.
        Assert.Contains(lesson.Steps[0].Look, l => l.Of == lesson.Cast[2].Name);
        Assert.All(lesson.Steps.SelectMany(s => s.Look).Where(l => l.Of == lesson.Cast[2].Name), l => Assert.True(l.Enemy));
        Assert.All(lesson.Steps.SelectMany(s => s.Look).Where(l => l.Of == lesson.Cast[0].Name || l.Of == lesson.Cast[1].Name), l => Assert.False(l.Enemy));
    }
}
