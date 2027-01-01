using Api.Features.Armies;
using Xunit;

namespace Api.UnitTests;

/// <summary>All units here are invented. Real datasheets never enter the repo.</summary>
public sealed class UnitGuideTests
{
    private const string Text = """
        DATASHEET: TEST WALKER

        ## STATS
        M 8" | T 9 | SV 3+ | W 10 | LD 6+ | OC 4

        ## CORE ABILITIES
        Damaged 4, Deadly Demise D3

        ## RANGED WEAPONS
        - Test Cannon - Calm [BLAST 1]: Range 36" | A D3+3 | BS 3+ | S 9 | AP -3 | D 2
        - Test Cannon - Hot [BLAST 1, HAZARDOUS]: Range 36" | A D3+3 | BS 3+ | S 10 | AP -4 | D 3
        - Test Lance [ONE SHOT]: Range 48" | A 1 | BS 3+ | S 14 | AP -3 | D D3+3
        - Test Sprayer [TORRENT, DEVASTATING WOUNDS: NON-VEHICLE]: Range 12" | A 6 | BS - | S 3 | AP 0 | D 1

        ## MELEE WEAPONS
        - Test Claw: Range Melee | A 5 | WS 3+ | S 12 | AP -2 | D 3

        ## ABILITIES
        Test Shield: Attacks that are too strong
        have -1 to wound rolls.
        Test Repair (Once per battle): You can do one of these:
        • Heal D3 wounds.
        • Nothing.

        ## UNIT COMPOSITION
        • 1 Test Walker model
        This model is equipped with: 1 Test Sprayer; 1 Test Claw.

        ## WARGEAR OPTIONS
        • This model can be equipped with 1 Test Lance.
        • The driver can have their Test Sprayer replaced with one of the following:
          - 1 Test Cannon
          - 1 Test Lance

        ## KEYWORDS
        VEHICLE; WALKER
        """;

    private const string List = """
        My list (500 Points)

        Test Walker (200 Points)
          • 1x Test Cannon
          • 1x Test Claw
        """;

    private static readonly Army Army = ArmyListReader.Read(List, [DatasheetReader.Read(Text)!]) with
    {
        Notes = ArmyNotes.Read("""
            { "abilities": { "test shield": "Harder to hurt with big guns." },
              "examples": { "TEST SHIELD": { "text": "A big gun rolls a 4.", "dice": [{ "value": 4, "works": false, "note": "no wound" }] } } }
            """).Must(),
    };

    private static GetUnit.Response Guide => UnitGuide.For(Army, "test-walker").Must();

    private static GetUnit.Profile Weapon(string name) => Guide.Weapons.Single(w => w.Name == name);

    [Fact]
    public void Reads_what_the_datasheet_says_besides_its_numbers()
    {
        var sheet = Army.Units[0].Sheet;

        Assert.Equal(["Damaged 4", "Deadly Demise D3"], sheet.Core);
        Assert.Equal(
            [
                new("Test Shield", "Attacks that are too strong have -1 to wound rolls."),
                new("Test Repair (Once per battle)", "You can do one of these:\n• Heal D3 wounds.\n• Nothing."),
            ],
            sheet.Abilities);
        Assert.Equal(
            [
                "This model can be equipped with 1 Test Lance.",
                "The driver can have their Test Sprayer replaced with one of the following:\n- 1 Test Cannon\n- 1 Test Lance",
            ],
            sheet.Swaps);
        Assert.Equal(5, sheet.Weapons.Count);
        Assert.Equal(("D3+3", null, "D3+3"), (sheet.Weapons[0].RolledAttacks, sheet.Weapons[0].RolledDamage, sheet.Weapons[2].RolledDamage));
    }

    [Fact]
    public void Carried_weapons_come_first_and_the_others_are_there_too() =>
        Assert.Equal(
            [("Test Cannon - Calm", 1), ("Test Cannon - Hot", 1), ("Test Claw", 1), ("Test Lance", 0), ("Test Sprayer", 0)],
            Guide.Weapons.Select(w => (w.Name, w.Count)));

    [Fact]
    public void Every_number_is_shown_as_printed_and_explained()
    {
        Assert.Equal(["36\"", "D3+3", "3+", "9", "-3", "2"], Weapon("Test Cannon - Calm").Stats.Select(s => s.Value));
        Assert.Equal(["5", "3+", "12", "-2", "3"], Weapon("Test Claw").Stats.Select(s => s.Value)); // no range
        Assert.Equal(["12\"", "6", "3", "0", "1"], Weapon("Test Sprayer").Stats.Select(s => s.Value)); // no skill
        Assert.Equal(["8\"", "9", "3+", "10", "6+", "4"], Guide.Stats.Select(s => s.Value));
        Assert.All(Guide.Weapons.SelectMany(w => w.Stats).Concat(Guide.Stats), s => Assert.NotEmpty(s.Means));
        Assert.All(Guide.Weapons, w => Assert.NotEmpty(w.InWords));
        Assert.StartsWith("Roll 5 dice.", Weapon("Test Claw").InWords);
    }

    [Fact]
    public void Abilities_are_explained_and_a_note_adds_plain_words()
    {
        Assert.Equal([("Damaged 4", null), ("Deadly Demise D3", "24.08")], Guide.Core.Select(c => (c.Name, c.Rule)));
        Assert.Contains("D3 mortal wounds", Guide.Core[1].Means);
        Assert.Equal(["Harder to hurt with big guns.", null], Guide.Abilities.Select(a => a.Plain));
        Assert.Contains("This ability doesn't work against VEHICLE.", Weapon("Test Sprayer").Keywords[1].Means);
    }

    [Fact]
    public void Every_ability_is_explained_once_with_the_weapons_that_have_it()
    {
        var explained = Guide.Explained;

        Assert.Equal(
            ["Test Shield", "Test Repair (Once per battle)", "Damaged 4", "Deadly Demise D3", "BLAST 1", "HAZARDOUS"],
            explained.Select(e => e.Name));
        Assert.Equal(["Test Cannon - Calm", "Test Cannon - Hot"], explained[4].Weapons);
        Assert.Equal(("24.05", null), (explained[4].Rule, explained[4].Text));
        Assert.Contains("Test Cannon - Calm", explained[4].Example!.Text);
        Assert.All(explained.Take(4), e => Assert.Empty(e.Weapons));
        Assert.Equal(6, explained[3].Example!.Dice![0].Value);
    }

    [Fact]
    public void A_note_adds_plain_words_and_an_example_to_an_ability_of_the_datasheet()
    {
        var (shield, repair) = (Guide.Explained[0], Guide.Explained[1]);

        Assert.Equal(("Harder to hurt with big guns.", "A big gun rolls a 4."), (shield.Means, shield.Example!.Text));
        Assert.Equal(new GetUnit.ExampleDie(4, false, "no wound"), shield.Example.Dice!.Single());
        Assert.StartsWith("Attacks that are too strong", shield.Text);
        Assert.Equal((null, null), (repair.Means, repair.Example));
    }

    [Fact]
    public void Averages_are_worked_out_by_hand_here()
    {
        // Claw: 5 attacks, 4/6 hit. Damage 3, but never more than the wounds of one model.
        // Line infantry   T3 SV5+ W1:  wound 5/6, no save at AP-2,  5 × 4/6 × 5/6 × 1   × 1 = 2.8
        // Armored squad   T4 SV3+ W2:  wound 5/6, save 5+,          5 × 4/6 × 5/6 × 4/6 × 2 = 3.7
        // Heavy infantry  T5 SV2+ 4++: wound 5/6, save 4+,          5 × 4/6 × 5/6 × 3/6 × 3 = 4.2
        // Big vehicle     T10 SV3+ W12: wound 4/6, save 5+,         5 × 4/6 × 4/6 × 4/6 × 3 = 4.4
        Assert.Equal([2.8, 3.7, 4.2, 4.4], Weapon("Test Claw").Against.Select(a => a.Damage));
        Assert.Equal([false, false, false, true], Weapon("Test Claw").Against.Select(a => a.Best));

        // Lance: one attack, 4/6 hit, 5/6 wound, no save at AP-3 against SV5+. D3+3 is 4, 5 or 6, capped at 1 and 2 wounds.
        // T10: S14 wounds on 3+, save 6+, 4/6 × 4/6 × 5/6 × 5 = 1.9
        Assert.Equal([0.6, 0.9, 0.8, 1.9], Weapon("Test Lance").Against.Select(a => a.Damage));

        // Cannon: D3+3 is 5 attacks on average, and one more for each 5 models. The squads have 10, 5 and 5 models.
        // 7 × 4/6 × 5/6 × 1 × 1 = 3.9;  6 × 4/6 × 5/6 × 5/6 × 2 = 5.6 (SV3+ at AP-3 is 6+)
        // 6 × 4/6 × 4/6 × 3/6 × 2 = 2.7;  5 × 4/6 × 2/6 × 5/6 × 2 = 1.9
        Assert.Equal([3.9, 5.6, 2.7, 1.9], Weapon("Test Cannon - Calm").Against.Select(a => a.Damage));

        Assert.Equal(["DEVASTATING WOUNDS: NON-VEHICLE"], Weapon("Test Sprayer").NotCounted);
        Assert.Empty(Weapon("Test Lance").NotCounted);
    }

    [Fact]
    public void An_ability_against_some_targets_only_counts_for_those()
    {
        var sheet = Text.Replace("- Test Claw:", """
            - Test Gatling [SUSTAINED HITS 2: NON-MONSTER/VEHICLE]: Range 24" | A 12 | BS 3+ | S 6 | AP -1 | D 1
            - HUNTER: MONSTER/VEHICLE Test Hook: Range Melee | A 2 | WS 4+ | S 8 | AP -2 | D 2
            - Test Claw:
            """);
        var weapons = UnitGuide.For(ArmyListReader.Read(List, [DatasheetReader.Read(sheet)!]), "test-walker").Must().Weapons;

        // 12 × (4/6 + 2/6) = 12 hits on a squad. T3: 12 × 5/6 × 5/6 = 8.3;  T4: 12 × 4/6 × 3/6 = 4;  T5: 12 × 4/6 × 2/6 = 2.7
        // A vehicle gets no extra hits: 8 × 2/6 × 3/6 = 1.3
        Assert.Equal([8.3, 4, 2.7, 1.3], weapons.Single(w => w.Name == "Test Gatling").Against.Select(a => a.Damage));

        // The hook may only attack the vehicle: 2 × 3/6 × 2/6 × 4/6 × 2 = 0.4
        var hook = weapons.Single(w => w.Name == "Test Hook");
        Assert.Equal([0, 0, 0, 0.4], hook.Against.Select(a => a.Damage));
        Assert.Equal("HUNTER: MONSTER/VEHICLE", hook.Keywords.Single().Name);
    }

    [Fact]
    public void Every_unit_of_the_practice_army_has_a_guide_in_both_languages()
    {
        foreach (var language in Helpers.Languages)
        {
            Helpers.In(language, () =>
            {
                Assert.All(PracticeArmy.Army.Units, unit =>
                {
                    var guide = UnitGuide.For(PracticeArmy.Army, unit.Id).Must();
                    Assert.NotEmpty(guide.Weapons);
                    Assert.All(guide.Weapons, w => Assert.True(w.Count > 0));
                    Assert.All(guide.Weapons.SelectMany(w => w.Keywords), k => Assert.NotNull(k.Rule));
                });
                return true;
            });
        }

        Assert.Equal(["BLAST 1", "TORRENT"], UnitGuide.For(PracticeArmy.Army, "flame-squad").Must().Weapons[0].Keywords.Select(k => k.Name).Order());
    }

    [Fact]
    public void An_unknown_unit_is_not_found() => Assert.Equal("unit", UnitGuide.For(Army, "nobody").MustFail().Code);

    [Theory]
    [InlineData("RAPID FIRE 2", "24.30", "2 more dice")]
    [InlineData("ANTI-FLY 2+", "24.03", "critical wound")]
    [InlineData("Feel No Pain 5+", "24.12", "On 5+")]
    [InlineData("BLAST", "24.05", "1 more dice ")]
    [InlineData("MADE UP", null, "no explanation yet")]
    public void Explains_a_printed_ability(string printed, string? rule, string means)
    {
        var keyword = KeywordLibrary.Explain(printed);

        Assert.Equal((printed, rule), (keyword.Name, keyword.Rule));
        Assert.Contains(means, keyword.Means);
    }
}
