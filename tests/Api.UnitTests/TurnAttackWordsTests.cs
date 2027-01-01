using Api.Common;
using Api.Features.Armies;
using Api.Features.Lessons;
using Api.Features.Opponents;
using Xunit;
using static Api.Common.Language;

namespace Api.UnitTests;

public sealed class TurnAttackWordsTests
{
    [Theory]
    [InlineData(Language.English, null)]
    [InlineData(Language.English, "D3+1")]
    [InlineData(Language.Spanish, null)]
    [InlineData(Language.Spanish, "D3+1")]
    public void The_turn_save_explains_the_number_and_shows_damage_and_wounds(string language, string? rolledDamage)
    {
        Helpers.In(language, () =>
        {
            var woundCount = rolledDamage is null ? 1 : 3;
            var printedDamage = rolledDamage ?? "2";
            var modelWounds = rolledDamage is null ? T("1 wound", "1 herida") : T("3 wounds", "3 heridas");
            var ending = T($"Each wound that gets through does {printedDamage} damage, and one model has {modelWounds}. A hurt model stays hurt.",
                $"Cada herida que pasa hace {printedDamage} de daño, y una miniatura tiene {modelWounds}. Una miniatura herida sigue herida.");

            for (var seed = 0; seed < 100; seed++)
            {
                var attack = Play(seed);
                attack = attack with
                {
                    Weapon = attack.Weapon with { Damage = 2, RolledDamage = rolledDamage },
                    Target = attack.Target with { Stats = attack.Target.Stats with { Wounds = woundCount } },
                };
                var (clash, full, turn) = Steps(attack, seed);
                Assert.True(clash.Roll.Wounds > 0);
                var save = Save(turn);
                var question = Save(full);
                Assert.NotNull(question.Ask);
                Assert.EndsWith($" {question.Ask.Why} {ending}", save.Text);
                Assert.DoesNotContain(ending, question.Text);
                Assert.Null(save.Ask);
                Assert.Equal(question.Look.Count + 2, save.Look.Count);
                Assert.Contains(save.Look, look => look.Of == attack.Weapon.Name
                    && look.Label == T("Damage (D)", "Daño (D)") && look.Value == printedDamage && !look.Enemy);
                Assert.Contains(save.Look, look => look.Of == attack.Target.Name
                    && look.Label == T("Wounds (W)", "Heridas (W)") && look.Value == $"{woundCount}" && look.Enemy);
                Assert.DoesNotContain(save.Table, row => row.Applies);
            }
            return true;
        });
    }

    [Theory]
    [InlineData(Language.English)]
    [InlineData(Language.Spanish)]
    public void Zero_wounds_end_the_attack_without_a_save(string language)
    {
        Helpers.In(language, () =>
        {
            var cases = 0;
            for (var seed = 0; seed < 400; seed++)
            {
                var attack = Play(seed);
                attack = attack with
                {
                    Weapon = new(attack.Weapon.Name, 24, 1, 6, 1, 0, 1),
                    Target = attack.Target with { Stats = attack.Target.Stats with { Toughness = 8, Save = 2, Invulnerable = null } },
                };
                var (clash, full, turn) = Steps(attack, seed);
                if (clash.Roll.Hits == 0 || clash.Roll.Wounds != 0) continue;

                cases++;
                foreach (var steps in new[] { full, turn })
                {
                    var wound = Assert.Single(steps, step => step.Title == T("Roll 2 of 3: to wound", "Tirada 2 de 3: herir"));
                    Assert.Equal(T("0 wounds.", "0 heridas."), wound.Roll?.Result);
                    Assert.DoesNotContain(steps, step => step.Title == T("Roll 3 of 3: the save", "Tirada 3 de 3: la salvación"));
                }
            }
            Assert.True(cases > 0);
            return true;
        });
    }

    [Theory]
    [InlineData(Language.English)]
    [InlineData(Language.Spanish)]
    public void An_impossible_save_explains_what_happens_to_one_or_more_wounds(string language)
    {
        Helpers.In(language, () =>
        {
            HashSet<int> counts = [];
            for (var seed = 0; seed < 100; seed++)
            {
                var attack = Play(seed);
                attack = attack with
                {
                    Weapon = new(attack.Weapon.Name, 24, 2, 3, 4, 1, 1),
                    Target = attack.Target with { Stats = attack.Target.Stats with { Toughness = 4, Save = 6, Invulnerable = null } },
                };
                var (clash, full, turn) = Steps(attack, seed);
                var wounds = clash.Roll.Wounds;
                counts.Add(wounds);
                var text = wounds == 1
                    ? T("You caused 1 wound. Your opponent cannot save it.", "Causaste 1 herida. Tu rival no puede salvarla.")
                    : T($"You caused {wounds} wounds. Your opponent cannot save them.", $"Causaste {wounds} heridas. Tu rival no puede salvarlas.");

                var question = Save(full);
                var save = Save(turn);
                Assert.Equal(text, question.Text);
                Assert.StartsWith(text, save.Text);
                Assert.Null(question.Roll);
                Assert.Null(save.Roll);
                if (wounds == 1)
                {
                    var tip = T("No roll this time: the wound gets through.", "Esta vez no hay tirada: pasa la herida.");
                    Assert.Equal(tip, question.Tip);
                    Assert.StartsWith(tip, save.Tip);
                }
            }
            Assert.Contains(1, counts);
            Assert.Contains(2, counts);
            return true;
        });
    }

    private static Attack Play(int seed)
    {
        var scene = new Scene(PracticeArmy.Army, new Random(seed)) { Opponents = [PracticeOpponent.Opponent] };
        return Turn.Play(scene).Shooting.Attack;
    }

    private static (Clash Clash, Step[] Full, Step[] Turn) Steps(Attack attack, int seed)
    {
        var random = new Random(seed);
        var rolled = attack.RollAttacks(random);
        var clash = new Clash(rolled, rolled.Example(random));
        return (clash, [.. AttackSteps.For(attack, new Random(seed))], [.. AttackSteps.Rolls(clash)]);
    }

    private static Step Save(Step[] steps) =>
        Assert.Single(steps, step => step.Title == T("Roll 3 of 3: the save", "Tirada 3 de 3: la salvación"));
}
