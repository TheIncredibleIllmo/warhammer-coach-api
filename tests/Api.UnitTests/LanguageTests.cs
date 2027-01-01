using System.Text.RegularExpressions;
using Api.Common;
using Api.Features.Armies;
using Api.Features.Lessons;
using Api.Features.Opponents;
using Api.Features.Players;
using Api.Features.Stratagems;
using Api.Features.Training;
using Xunit;
using static Api.UnitTests.Helpers;

namespace Api.UnitTests;

/// <summary>Both languages must teach the same thing: only the words differ.</summary>
public sealed class LanguageTests
{
    public static TheoryData<string> Lessons => [.. Lesson.For(PracticeArmy.Army).Select(l => l.Id)];

    [Theory]
    [InlineData("es-419", true)]
    [InlineData("es-MX", true)]
    [InlineData("es-ES", true)]
    [InlineData("en-US", false)]
    [InlineData("de-DE", false)]
    public void Every_kind_of_Spanish_gets_Spanish(string language, bool spanish) =>
        Assert.Equal(spanish ? "sí" : "yes", In(language, () => Language.T("yes", "sí")));

    [Fact]
    public void Every_card_has_the_same_key_and_the_same_right_answer()
    {
        var english = In(Language.English, () => CardLibrary.Cards);
        var spanish = In(Language.Spanish, () => CardLibrary.Cards);

        Assert.Equal(english.Keys.Order(), spanish.Keys.Order());
        Assert.All(english.Values, card =>
        {
            var other = spanish[card.Key];
            Assert.Equal((card.Skill, card.Options.Count), (other.Skill, other.Options.Count));
            Assert.Equal(card.Options.ToList().IndexOf(card.Answer), other.Options.ToList().IndexOf(other.Answer));
            Assert.Equal(other.Options.Count, other.Options.Distinct().Count());
            Assert.All(other.Options, option => Assert.InRange(option.Length, 1, AnswerCard.LongestOption));
            Assert.NotEqual(card.Question, other.Question);
            Assert.NotEqual(card.Why, other.Why);
        });
    }

    [Fact]
    public void Cards_borrow_the_same_units()
    {
        string[] Cast(string language) =>
            In(language, () => CardLibrary.Cards.Values.OrderBy(c => c.Key).Select(c => string.Join('|', Casting.Cast(c, PracticeArmy.Army).Select(f => f.Of))).ToArray());

        Assert.Equal(Cast(Language.English), Cast(Language.Spanish));
    }

    [Theory]
    [MemberData(nameof(Lessons))]
    public void Every_lesson_has_the_same_steps_answers_and_dice(string id)
    {
        for (var seed = 0; seed < 50; seed++)
        {
            GetLesson.Response Build() => GetLesson.Build(new(id, null, null, null), new Scene(PracticeArmy.Army, new Random(seed))).Must();
            var (english, spanish) = (In(Language.English, Build), In(Language.Spanish, Build));

            Assert.NotEqual(english.Title, spanish.Title);
            Assert.Equal(english.Steps.Count, spanish.Steps.Count);
            Assert.All(english.Steps.Zip(spanish.Steps), pair =>
            {
                var (one, two) = pair;
                Assert.NotEqual(one.Text, two.Text);
                Assert.Equal((one.Look.Count, one.Table.Count, one.Fallen, one.Tip is null), (two.Look.Count, two.Table.Count, two.Fallen, two.Tip is null));
                Assert.Equal(one.Roll?.Dice, two.Roll?.Dice);
                Assert.Equal((one.Roll?.Target, one.Roll?.Yours), (two.Roll?.Target, two.Roll?.Yours));
                Assert.Equal(one.Ask is null, two.Ask is null);
                if (one.Ask is not { } ask || two.Ask is not { } other) return;
                Assert.Equal(ask.Options.Count, other.Options.Distinct().Count());
                Assert.Equal(ask.Options.ToList().IndexOf(ask.Answer), other.Options.ToList().IndexOf(other.Answer));
                Assert.Contains(other.Answer, other.Options);
            });
        }
    }

    /// <summary>Everything a player can read. Seeded, so both languages list the same texts in the same order.</summary>
    private static List<string> Texts() =>
    [
        .. CardLibrary.Cards.Values.OrderBy(c => c.Key, StringComparer.Ordinal)
            .SelectMany(c => (string[])[c.Question, c.Why, .. c.Options, .. c.Facts.SelectMany(f => (string[])[f.Label, f.Value])]),
        .. Lesson.For(PracticeArmy.Army).SelectMany(l => (string[])[l.Title, l.Pitch]),
        .. Lesson.For(PracticeArmy.Army).SelectMany(l => Enumerable.Range(0, 20)
            .SelectMany(seed => GetLesson.Build(new(l.Id, null, null, null), new Scene(PracticeArmy.Army, new Random(seed))).Must().Steps)
            .SelectMany(s => (string[])[
                s.Title, s.Text, s.Tip ?? "", s.Roll?.Result ?? "", s.Ask?.Text ?? "", s.Ask?.Why ?? "", .. s.Ask?.Options ?? [],
                .. s.Look.SelectMany(k => (string[])[k.Of, k.Label, k.Value, k.Means]),
                .. s.Table.SelectMany(r => (string[])[r.When, r.Result])])),
        .. Skill.All.SelectMany(s => (string[])[s.Name, s.Pitch, s.Help]),
        .. Stratagem.All.SelectMany(s => (string[])[s.Does, s.Moment, s.Tip, s.When, s.TurnName]),
    ];

    /// <summary>Only names printed in the English books, and short words that happen to be the same, may match.</summary>
    [Fact]
    public void No_English_is_left_in_Spanish()
    {
        string[] same =
        [
            "No", "Total", "Invulnerable",
            .. Stratagem.All.Select(s => s.Name),
            .. PracticeArmy.Army.Units.Concat(PracticeOpponent.Opponent.Units).SelectMany(u => (string[])[u.Name, .. u.Weapons.Select(w => w.Name)]),
        ];
        var (english, spanish) = (In(Language.English, Texts), In(Language.Spanish, Texts));

        Assert.Equal(english.Count, spanish.Count);
        var left = english.Zip(spanish)
            .Where(t => t.First == t.Second && Regex.IsMatch(t.First, "[a-z]{2}"))
            .Select(t => Regex.Replace(t.First, @"^\d\. ", ""))
            .Where(t => !t.Split(", ").All(same.Contains))
            .Concat(spanish.Where(t => Regex.IsMatch(t, @"\b(the|your|you|with|that|when|turn|of|to|is|or|more)\b", RegexOptions.IgnoreCase)))
            .Distinct();
        Assert.Empty(left);
    }

    /// <summary>The owner's rule: "dice", also for one. See docs/wording.md in the shared repo.</summary>
    [Fact]
    public void The_player_never_reads_die() =>
        Assert.Empty(In(Language.English, Texts).Where(t => Regex.IsMatch(t, @"\bdie\b", RegexOptions.IgnoreCase)).Distinct());

    [Fact]
    public void Skills_and_stratagems_keep_their_ids()
    {
        Assert.Equal(In(Language.English, () => Skill.All.Select(s => (s.Id, s.Lesson))), In(Language.Spanish, () => Skill.All.Select(s => (s.Id, s.Lesson))));
        Assert.Equal(
            In(Language.English, () => Stratagem.All.Select(s => (s.Id, s.Name, s.Turn, s.Phase, s.Source))),
            In(Language.Spanish, () => Stratagem.All.Select(s => (s.Id, s.Name, s.Turn, s.Phase, s.Source))));
    }

    [Theory]
    [InlineData(Language.English, "Either turn, Shooting or Fight phase", "Either turn, any phase")]
    [InlineData(Language.Spanish, "Cualquier turno, fase de Disparo o Combate", "Cualquier turno, cualquier fase")]
    public void A_stratagem_says_when_in_words(string language, string two, string any)
    {
        string When(string phase) => In(language, () => (Stratagem.All[0] with { Phase = phase }).When);

        Assert.Equal((two, any), (When("Shooting or Fight"), When(Stratagem.AnyPhase)));
    }

    [Theory]
    [InlineData(Language.English, 1, "1 mortal wound")]
    [InlineData(Language.English, 3, "3 mortal wounds")]
    [InlineData(Language.Spanish, 1, "1 herida mortal")]
    [InlineData(Language.Spanish, 3, "3 heridas mortales")]
    public void Counting_uses_the_right_ending(string language, int number, string expected) =>
        Assert.Equal(expected, In(language, () => Say.Count(number, Language.T("mortal wound", "herida mortal"))));

    [Fact]
    public void Messages_about_a_bad_request_follow_the_language()
    {
        string Message() => new SavePlayer.Validator().Validate(new SavePlayer.Request("", "custodes", 10)).Errors.Single().ErrorMessage;

        Assert.Equal(("Enter a callsign.", "Escribe un apodo."), (In(Language.English, Message), In(Language.Spanish, Message)));
    }
}
