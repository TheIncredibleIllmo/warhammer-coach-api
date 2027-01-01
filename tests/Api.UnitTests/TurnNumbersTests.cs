using Api.Common;
using Api.Features.Armies;
using Api.Features.Lessons;
using Api.Features.Lessons.Content;
using Api.Features.Opponents;
using Xunit;

namespace Api.UnitTests;

/// <summary>Every number a step uses stands on the screen, with its name in words.</summary>
public sealed class TurnNumbersTests
{
    private static (Turn Turn, IReadOnlyList<Step> Steps)[] Plays(string language) => Helpers.In(language, () => Enumerable.Range(0, 300).Select(seed =>
    {
        var scene = new Scene(PracticeArmy.Army, new Random(seed)) { Opponents = [PracticeOpponent.Opponent] };
        scene = scene with { Turn = Turn.Play(scene) };
        return (scene.Turn, (IReadOnlyList<Step>)[.. PlayTurnLesson.Steps(scene)]);
    }).ToArray());

    [Theory]
    [InlineData(Language.English, "Range", "the enemy is {0}\" away, so you can shoot")]
    [InlineData(Language.Spanish, "Alcance", "el enemigo está a {0}\", así que puedes disparar")]
    public void The_shot_shows_the_range_next_to_the_distance(string language, string label, string means) => Assert.All(Plays(language), play =>
    {
        var weapon = play.Turn.Shooting.Attack.Weapon;
        var look = Assert.Single(play.Steps.SelectMany(s => s.Look), l => l.Label == label);

        Assert.Contains(look, play.Steps[3].Look);
        Assert.Equal(new Look(weapon.Name, label, $"{weapon.Range}\"", string.Format(means, weapon.Range * 3 / 4)), look);
    });

    [Theory]
    [InlineData(Language.English)]
    [InlineData(Language.Spanish)]
    public void The_answer_of_the_enemy_shows_every_number_needed(string language)
    {
        var spanish = language == Language.Spanish;
        var title = spanish ? "Te responden" : "They hit back";
        var answers = Plays(language).Where(p => p.Turn.Answer is not null).ToArray();

        Assert.NotEmpty(answers);
        Assert.All(answers, play =>
        {
            var (attack, roll) = play.Turn.Answer!;
            var rows = play.Steps.Single(s => s.Title == title).Table;

            Assert.Equal(Row(roll.Hits, attack.Dice, Needed(attack.HitNeeded)), rows[2].Result);
            Assert.Equal(Row(roll.Wounds, roll.Hits - roll.Lethal, Needed(attack.WoundNeeded)), rows[3].Result);
            Assert.Equal(Row(roll.Through, roll.Wounds - roll.Critical, Save(attack.SaveNeeded)), rows[4].Result);
        });

        // Nobody rolls when the roll before left nothing, so there is no number to show.
        static string Row(int count, int rolled, string needed) => rolled == 0 ? $"{count}" : $"{count}, {needed}";

        string Needed(int? number) => number switch
        {
            null => spanish ? "sin tirar" : "no roll needed",
            6 => spanish ? "necesitaban un 6" : "they needed a 6",
            _ => spanish ? $"necesitaban {number} o más" : $"they needed {number} or more",
        };

        string Save(int? number) => number switch
        {
            null => spanish ? "no podías salvar" : "you could not save",
            6 => spanish ? "necesitabas un 6 para salvar" : "you needed a 6 to save",
            _ => spanish ? $"necesitabas {number} o más para salvar" : $"you needed {number} or more to save",
        };
    }

    [Fact]
    public void A_roll_that_was_skipped_shows_no_number_needed()
    {
        var turn = Plays(Language.English).First(p => p.Turn.Answer is not null).Turn;
        var (attack, roll) = turn.Answer!;
        // Every hit wounds by itself (Lethal Hits), and every wound skips the save (Devastating Wounds).
        var skipped = roll with { Hits = 2, Lethal = 2, Wounds = 2, Critical = 2, Through = 2, Damage = [1, 1] };

        var rows = Helpers.In(Language.English, () =>
        {
            var scene = new Scene(PracticeArmy.Army, new Random(0)) { Turn = turn with { Answer = new(attack, skipped) } };
            return PlayTurnLesson.Steps(scene).Single(s => s.Title == "They hit back").Table;
        });

        Assert.Equal("2", rows[3].Result);
        Assert.Equal("2", rows[4].Result);
    }

    [Theory]
    [InlineData(Language.English, "Move (M)", "Armor Penetration (AP)")]
    [InlineData(Language.Spanish, "Movimiento (M)", "Penetración de Armadura (AP)")]
    public void No_short_name_stands_alone(string language, string move, string ap)
    {
        var labels = Plays(language).SelectMany(p => p.Steps).SelectMany(s => s.Look).Select(l => l.Label).ToHashSet();

        Assert.Contains(move, labels);
        Assert.Contains(ap, labels);
        Assert.DoesNotContain("M", labels);
        Assert.DoesNotContain("AP", labels);
    }

    [Theory]
    [InlineData(Language.English, "Normal move", "Shoot and charge as usual", "Advance", "plus 1 dice. No charge, only Assault weapons shoot")]
    [InlineData(Language.Spanish, "Movimiento normal", "Dispara y carga como siempre", "Avanzar", "más 1 dado. Sin carga, solo disparan las armas Assault")]
    public void Both_moves_are_explained_before_the_player_picks_one(string language, string normal, string usual, string advance, string price) => Assert.All(Plays(language), play =>
    {
        var move = play.Turn.Holder.Stats.Move;
        var step = play.Steps[1];

        Assert.Equal([new Row(normal, $"{move}\". {usual}"), new Row(advance, $"{move}\" {price}")], step.Table);
        Assert.Equal(step.Ask!.Options, step.Table.Select(r => r.When));
    });

    [Theory]
    [InlineData(Language.English, "How likely is the charge?", "In this lesson you always try it: the plan needs it.")]
    [InlineData(Language.Spanish, "¿Qué tan probable es la carga?", "En esta lección siempre lo intentas: el plan lo necesita.")]
    public void The_charge_does_not_promise_a_choice(string language, string title, string always) => Assert.All(Plays(language).Where(p => p.Turn.ChargeDice.Count > 0), play =>
        Assert.EndsWith(always, play.Steps.Single(s => s.Title == title).Text));
}
