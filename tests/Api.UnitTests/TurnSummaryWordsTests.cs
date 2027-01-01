using Api.Common;
using Api.Features.Armies;
using Api.Features.Lessons;
using Api.Features.Lessons.Content;
using Api.Features.Opponents;
using Xunit;

namespace Api.UnitTests;

public sealed class TurnSummaryWordsTests
{
    private static (Turn Turn, IReadOnlyList<Step> Steps) Play(int seed, int? enemyModels)
    {
        var opponent = PracticeOpponent.Opponent;
        if (enemyModels is { } models)
        {
            var guard = opponent.Units.Single(unit => unit.Name == "Anchor Guard");
            opponent = opponent with { Units = [guard with { Models = models }] };
        }

        var scene = new Scene(PracticeArmy.Army, new Random(seed)) { Opponents = [opponent] };
        scene = scene with { Turn = Turn.Play(scene) };
        return (scene.Turn, [.. PlayTurnLesson.Steps(scene)]);
    }

    private static IEnumerable<(Turn Turn, IReadOnlyList<Step> Steps)> Plays(string language, int? enemyModels = null) =>
        Enumerable.Range(0, 400).Select(seed => Helpers.In(language, () => Play(seed, enemyModels)));

    [Theory]
    [InlineData(Language.English)]
    [InlineData(Language.Spanish)]
    public void Closing_tip_follows_the_turn(string language)
    {
        var spanish = language == Language.Spanish;
        var nobody = spanish ? "tus disparos no retiraron a nadie" : "your shots removed nobody";
        var rest = spanish ? "El combate retiró el resto." : "The fight removed the rest.";
        var all = spanish ? "El combate los retiró a todos." : "The fight removed all of them.";
        var one = spanish ? "El combate la retiró." : "The fight removed it.";
        var only = spanish ? "Por eso la respuesta vino solo de" : "So only";
        var plays = Plays(language).Concat(Plays(language, 1)).Concat(Plays(language, 2)).ToArray();

        Assert.Contains(plays, p => p.Turn is { Fight: null, Shooting.Fallen: 0 });
        Assert.Contains(plays, p => p.Turn is { TookMiddle: true, Shooting.Fallen: > 0 });
        Assert.Contains(plays, p => p.Turn is { TookMiddle: true, Shooting.Fallen: 0, Enemy.Models: > 1 });
        Assert.Contains(plays, p => p.Turn is { TookMiddle: true, Enemy.Models: 1 });
        Assert.Contains(plays, p => p.Turn is { Answer: not null, Fallen: > 0 });
        Assert.Contains(plays, p => p.Turn is { Answer: not null, Fallen: 0 });

        Assert.All(plays, play =>
        {
            var (turn, steps) = play;
            var tip = Assert.IsType<string>(steps[^1].Tip);
            Assert.DoesNotContain(spanish ? "retiraron 0 miniaturas" : "removed 0 models", tip);
            Assert.Equal(turn.Shooting.Fallen == 0, tip.Contains(nobody, StringComparison.Ordinal));
            Assert.Equal(turn.TookMiddle && turn.Shooting.Fallen > 0, tip.Contains(rest, StringComparison.Ordinal));
            Assert.Equal(turn.TookMiddle && turn.Shooting.Fallen == 0 && turn.Enemy.Models > 1, tip.Contains(all, StringComparison.Ordinal));
            Assert.Equal(turn.TookMiddle && turn.Enemy.Models == 1, tip.Contains(one, StringComparison.Ordinal));

            var fewerHitBack = turn.Answer is not null && turn.EnemyLeft < turn.Enemy.Models;
            Assert.Equal(fewerHitBack, tip.Contains(only, StringComparison.Ordinal));
            if (fewerHitBack)
            {
                Assert.Contains(spanish ? $"{only} {turn.EnemyLeft}." : $"{only} {turn.EnemyLeft} could hit back.", tip);
            }
        });
    }

    [Theory]
    [InlineData(Language.English)]
    [InlineData(Language.Spanish)]
    public void One_model_uses_the_singular_in_the_summary(string language)
    {
        var spanish = language == Language.Spanish;
        var plural = spanish ? @"\b1 miniaturas\b" : @"\b1 models\b";
        var singular = spanish ? "1 miniatura" : "1 model";
        var plays = Plays(language).Concat(Plays(language, 1)).Concat(Plays(language, 2)).ToArray();

        Assert.Contains(plays, p => p.Turn is { Shooting.Left: 2, Fight.Left: 1 });
        Assert.Contains(plays, p => p.Turn.Shooting.Left == 1);
        Assert.All(plays, play =>
        {
            var (turn, steps) = play;
            var end = steps[^1];
            Assert.DoesNotMatch(plural, end.Tip!);
            Assert.All(end.Look, look => Assert.DoesNotMatch(plural, look.Means));
            Assert.DoesNotMatch(plural, end.Table[1].Result);
            Assert.DoesNotMatch(plural, end.Table[3].Result);
            if (turn.Fight is { Left: 1 })
            {
                Assert.Equal($"{turn.Shooting.Left} → {singular}", end.Table[3].Result);
            }

            if (turn.Shooting.Left == 1)
            {
                Assert.Equal($"{turn.Enemy.Models} → {singular}", end.Table[1].Result);
            }
        });
    }

    [Theory]
    [InlineData(Language.English)]
    [InlineData(Language.Spanish)]
    public void Move_says_you_can_still_charge_this_turn(string language)
    {
        var expected = language == Language.Spanish
            ? "Así todavía puedes cargar este turno."
            : "This way you can still charge this turn.";
        Assert.All(Plays(language), play => Assert.EndsWith(expected, play.Steps[2].Text));
    }

    [Theory]
    [InlineData(Language.English)]
    [InlineData(Language.Spanish)]
    public void Charge_says_which_model_to_reach_and_how_far_away_it_is(string language)
    {
        var spanish = language == Language.Spanish;
        var title = spanish ? "¿Qué tan probable es la carga?" : "How likely is the charge?";
        var plays = Plays(language).Where(p => p.Turn.ChargeDice.Count > 0).ToArray();

        Assert.NotEmpty(plays);
        Assert.All(plays, play =>
        {
            var (turn, steps) = play;
            var risk = Assert.Single(steps, step => step.Title == title);
            var expected = spanish
                ? $"Para cargar, {turn.Fighter.Name} debe llegar a la miniatura enemiga más cercana. Está a {turn.Distance}\" de distancia."
                : $"To charge, {turn.Fighter.Name} must reach the closest enemy model. It is {turn.Distance}\" away.";
            Assert.Contains(expected, risk.Text);
        });
    }
}
