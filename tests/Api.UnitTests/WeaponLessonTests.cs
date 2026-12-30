using System.Text.RegularExpressions;
using Api.Common;
using Api.Features.Armies;
using Api.Features.Lessons;
using Xunit;
using static Api.UnitTests.Helpers;

namespace Api.UnitTests;

/// <summary>The attack lesson builds its sentences from many parts. These tests play every combination of them, with fixed dice, in both languages.</summary>
public sealed partial class WeaponLessonTests
{
    private const int Seeds = 10;

    private static readonly Unit Line = PracticeArmy.Army.Find("line-squad")!;

    private static readonly IReadOnlyList<Attack> Attacks = [.. Combinations()];

    private sealed record Played(Attack Attack, string Language, int Seed, IReadOnlyList<Step> Steps)
    {
        public string Where(string text) => $"{Language}, seed {Seed}, {Attack.Weapon}: {text}";
    }

    [Fact]
    public void Every_step_teaches_something()
    {
        foreach (var played in All())
        {
            foreach (var step in played.Steps)
            {
                if (step.Ask is not { } ask)
                {
                    Assert.False(step.Roll is null && string.IsNullOrWhiteSpace(step.Text + step.Tip), played.Where(step.Title));
                    continue;
                }

                Assert.True(ask.Options.Contains(ask.Answer), played.Where($"{ask.Text} has no right answer"));
                Assert.True(ask.Options.Count > 1 && ask.Options.Distinct().Count() == ask.Options.Count, played.Where($"{ask.Text} has poor options"));
                Assert.False(string.IsNullOrWhiteSpace(ask.Help), played.Where($"{ask.Text} has no help"));
            }
        }
    }

    [Fact]
    public void Every_sentence_is_well_formed()
    {
        foreach (var played in All())
        {
            foreach (var text in played.Steps.SelectMany(Texts))
            {
                Assert.False(string.IsNullOrWhiteSpace(text) || text.Contains("  ") || text.Contains(" .") || text.Contains(".."), played.Where(text));
                Assert.False(WrongPlural().IsMatch(text), played.Where(text));
            }
        }
    }

    [Fact]
    public void Each_roll_has_the_dice_that_are_left()
    {
        foreach (var (attack, language, seed, steps) in All())
        {
            var weapon = attack.Weapon;
            var spanish = language == Language.Spanish;
            Step? Find(string english, string translated) => steps.SingleOrDefault(s => s.Title.StartsWith(spanish ? translated : english, StringComparison.Ordinal));

            var dice = int.Parse(Find("Count your dice", "Cuenta tus dados")!.Ask!.Answer);
            var hit = Find("Roll 1 of 3", "Tirada 1 de 3")!.Roll;
            Assert.Equal(weapon.Torrent ? 0 : dice, hit?.Dice.Count ?? 0);
            var sixes = hit?.Dice.Count(d => d == 6) ?? 0;
            var hits = hit is null ? dice : hit.Dice.Count(d => d >= hit.Target) + sixes * weapon.SustainedHits;
            var lethal = weapon.Lethal ? sixes : 0;

            if (Find("Roll 2 of 3", "Tirada 2 de 3") is not { } second)
            {
                Assert.Equal(0, hits);
                continue;
            }

            Assert.Equal(hits - lethal, second.Roll?.Dice.Count ?? 0);
            IReadOnlyList<int> thrown = second.Roll is { } wound ? [.. wound.Dice, .. wound.Again] : [];
            var wounds = lethal + thrown.Count(d => d >= second.Roll!.Target);
            var critical = weapon.Devastating ? thrown.Count(d => d == 6) : 0;

            if (Find("Roll 3 of 3", "Tirada 3 de 3") is not { } third) Assert.Equal(0, wounds);
            else Assert.Equal(attack.SaveNeeded is null ? 0 : wounds - critical, third.Roll?.Dice.Count ?? 0);
        }
    }

    [Fact]
    public void Spanish_has_no_plain_English()
    {
        string[] same = ["No", "Total", "Invulnerable", Line.Name, "Test Gun"];
        var english = All().Where(p => p.Language == Language.English).ToDictionary(p => (p.Attack, p.Seed));

        foreach (var played in All().Where(p => p.Language == Language.Spanish))
        {
            var pairs = english[(played.Attack, played.Seed)].Steps.SelectMany(Texts).Zip(played.Steps.SelectMany(Texts), (from, to) => (from, to));
            foreach (var (from, to) in pairs)
            {
                var copied = from == to && Letters().IsMatch(to) && !to.Split(", ").All(same.Contains);
                Assert.False(copied || EnglishWord().IsMatch(to), played.Where(to));
            }
        }
    }

    private static IEnumerable<Played> All() =>
        from attack in Attacks
        from language in Languages
        from seed in Enumerable.Range(0, Seeds)
        select new Played(attack, language, seed, In(language, () => AttackSteps.For(attack, new Random(seed)).ToList()));

    private static IEnumerable<Attack> Combinations()
    {
        bool[] both = [false, true];
        return from ability in new[] { "", "LETHAL HITS", "DEVASTATING WOUNDS" } // Both together have no lesson.
               from rolledAttacks in both
               from rolledDamage in both
               from sustained in both
               from twin in both
               from torrent in both
               from save in both
               from count in new[] { 1, 2 }
               let weapon = new Weapon("Test Gun", 24, rolledAttacks ? 0 : count, 3, 4, 1, rolledDamage ? 0 : 2)
               {
                   Count = count,
                   RolledAttacks = rolledAttacks ? "D6" : null,
                   RolledDamage = rolledDamage ? "D3" : null,
                   SustainedHits = sustained ? 1 : 0,
                   TwinLinked = twin,
                   Torrent = torrent,
                   Lethal = ability == "LETHAL HITS",
                   Devastating = ability == "DEVASTATING WOUNDS",
               }
               select new Attack(Line, weapon, Line with { Models = 5, Stats = new(6, 4, save ? 3 : 6, 2, 6, 1) });
    }

    private static IEnumerable<string> Texts(Step step) =>
    [
        step.Title, step.Text, step.Rule,
        .. step.Tip is { } tip ? [tip] : Array.Empty<string>(),
        .. step.Roll is { } roll ? [roll.Result] : Array.Empty<string>(),
        .. step.Ask is { } ask ? [ask.Text, ask.Why, .. ask.Help is { } help ? [help] : Array.Empty<string>(), .. ask.Options] : Array.Empty<string>(),
        .. step.Look.SelectMany(l => new[] { l.Of, l.Label, l.Value, l.Means }),
        .. step.Table.SelectMany(r => new[] { r.When, r.Result }),
    ];

    [GeneratedRegex(@"\b1 (hits|wounds|attacks|dice|heridas|impactos|ataques|dados)\b", RegexOptions.IgnoreCase)]
    private static partial Regex WrongPlural();

    [GeneratedRegex(@"\b(the|your|you|with|that|when|turn|of|to|is|or|more)\b", RegexOptions.IgnoreCase)]
    private static partial Regex EnglishWord();

    [GeneratedRegex("[a-z]{2}")]
    private static partial Regex Letters();
}
