using Api.Common;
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
        Assert.Equal("6 attacks. Every attack hits, up to 12\" away. Roll them all to wound.", Weapon("Test Sprayer").InWords);
        Assert.EndsWith("Against 5 or more models, BLAST adds dice.", Weapon("Test Cannon - Calm").InWords);
    }

    [Fact]
    public void Abilities_are_explained_and_a_note_adds_plain_words()
    {
        Assert.Equal([("Damaged 4", null), ("Deadly Demise D3", "24.08")], Guide.Core.Select(c => (c.Name, c.Rule)));
        Assert.Contains("D3 mortal wounds", Guide.Core[1].Means);
        Assert.Equal(["Harder to hurt with big guns.", null], Guide.Abilities.Select(a => a.Plain));
        Assert.Contains("It doesn't work against vehicles.", Weapon("Test Sprayer").Keywords[1].Means);
    }

    [Fact]
    public void The_best_target_is_never_one_the_weapon_is_no_use_against()
    {
        var unit = Army.Units[0] with { Weapons = [new("Long Shot", 48, 1, 3, 8, 0, 12) { Count = 1 }] };
        var against = UnitGuide.For(Army with { Units = [unit] }, unit.Id).Must().Weapons.First(w => w.Name == "Long Shot").Against;

        Assert.Equal(GetUnit.Strength.None, against[3].Strength); // one wound in nine, but then the whole vehicle
        Assert.NotEqual(GetUnit.Strength.None, against.Single(a => a.Best).Strength);
    }

    [Fact]
    public void A_word_that_only_the_printed_text_has_is_explained_too()
    {
        var army = Army with { Notes = ArmyNotes.Read("""{ "abilities": { "Test Repair (Once per battle)": "It can mend itself." } }""").Must() };
        var repair = UnitGuide.For(army, Army.Units[0].Id).Must().Explained.Single(e => e.Name.StartsWith("Test Repair", StringComparison.Ordinal));

        Assert.Equal(("It can mend itself.", "D3"), (repair.Means, repair.Words.Single().Name)); // printed: "Heal D3 wounds"
    }

    [Fact]
    public void Abilities_of_a_weapon_stand_with_that_weapon_only()
    {
        Assert.Equal(["Test Shield", "Test Repair (Once per battle)", "Damaged 4", "Deadly Demise D3"], Guide.Explained.Select(e => e.Name));
        Assert.Equal(6, Guide.Explained[3].Example!.Dice![0].Value);

        var blast = Weapon("Test Cannon - Calm").Keywords.Single();
        Assert.Equal(("BLAST 1", "24.05"), (blast.Name, blast.Rule));
        Assert.Contains("That is the 1 in the name.", blast.Means);
        Assert.Equal("D3+4 dice", blast.Example!.Sums![1].Result); // the numbers of this weapon: D3+3, and 1 more
    }

    [Fact]
    public void A_weapon_with_modes_is_one_weapon()
    {
        Assert.Equal([("Test Cannon", "Calm"), ("Test Cannon", "Hot"), ("Test Claw", null)], Guide.Weapons.Take(3).Select(w => (w.Weapon, w.Mode)));
    }

    [Fact]
    public void Explanations_bring_the_words_a_beginner_does_not_know()
    {
        Assert.Equal(["Mortal wounds", "D3"], Guide.Explained[3].Words.Select(w => w.Name));
        Assert.Empty(Guide.Explained[0].Words);
    }

    [Fact]
    public void Nobody_is_sent_back_to_the_page_they_are_on() => Assert.DoesNotContain("datasheet", Guide.Core[0].Means);

    [Fact]
    public void A_note_adds_plain_words_and_an_example_to_an_ability_of_the_datasheet()
    {
        var (shield, repair) = (Guide.Explained[0], Guide.Explained[1]);

        Assert.Equal(("Harder to hurt with big guns.", "A big gun rolls a 4."), (shield.Means, shield.Example!.Text));
        Assert.Equal(new GetUnit.ExampleDie(4, false, "no wound"), shield.Example.Dice!.Single());
        Assert.StartsWith("Attacks that are too strong", shield.Text);
        Assert.Equal((null, null), (repair.Means, repair.Example));
    }

    private static double[] Averages(string weapon, Unit? unit = null)
    {
        UnitGuide.Target[] targets = [UnitGuide.LightInfantry, UnitGuide.ArmoredSquad, new("Heavy", 5, new(0, 5, 2, 3, 0, 0, 4)) { Keywords = ["INFANTRY"] }, UnitGuide.BigVehicle];
        var profile = (unit ?? Army.Units[0]).Weapons.Concat((unit ?? Army.Units[0]).Sheet.Weapons).First(w => w.Name == weapon);
        return [.. targets.Select(t => Math.Round(UnitGuide.Damage(profile, t), 1))];
    }

    [Fact]
    public void The_page_says_what_usually_happens_in_models_or_wounds()
    {
        var claw = Weapon("Test Claw").Against;

        // 5 attacks that hurt about half of the time: 3 soldiers of 10, 2 of 5, 1 of 5 with three wounds, and 3 wounds of 12.
        Assert.Equal(["Usually removes 3 of 10 models", "Usually removes 2 of 5 models", "Usually removes 1 of 5 models", "Usually takes 3 of its 12 wounds"], claw.Select(a => a.Result));
        Assert.Equal([GetUnit.Strength.Fair, GetUnit.Strength.Fair, GetUnit.Strength.Weak, GetUnit.Strength.Fair], claw.Select(a => a.Strength));
        Assert.Equal([false, true, false, false], claw.Select(a => a.Best)); // 37% of the squad on average, the largest share
        Assert.Equal("10 models with 1 wound each. Toughness 3, save 5+.", claw[0].Facts);
        Assert.Equal("5 models with 3 wounds each. Toughness 5, save 2+, or 4+ whatever the AP.", claw[2].Facts);
        Assert.Equal("1 model with 12 wounds. Toughness 10, save 3+.", claw[3].Facts);
    }

    [Fact]
    public void Averages_are_worked_out_by_hand_here()
    {
        // Claw: 5 attacks, 4/6 hit. Damage 3, but never more than the wounds of one model.
        // Line infantry   T3 SV5+ W1:  wound 5/6, no save at AP-2,  5 × 4/6 × 5/6 × 1   × 1 = 2.8
        // Armored squad   T4 SV3+ W2:  wound 5/6, save 5+,          5 × 4/6 × 5/6 × 4/6 × 2 = 3.7
        // Heavy infantry  T5 SV2+ 4++: wound 5/6, save 4+,          5 × 4/6 × 5/6 × 3/6 × 3 = 4.2
        // Big vehicle     T10 SV3+ W12: wound 4/6, save 5+,         5 × 4/6 × 4/6 × 4/6 × 3 = 4.4
        Assert.Equal([2.8, 3.7, 4.2, 4.4], Averages("Test Claw"));

        // Lance: one attack, 4/6 hit, 5/6 wound, no save at AP-3 against SV5+. D3+3 is 4, 5 or 6, capped at 1 and 2 wounds.
        // T10: S14 wounds on 3+, save 6+, 4/6 × 4/6 × 5/6 × 5 = 1.9
        Assert.Equal([0.6, 0.9, 0.8, 1.9], Averages("Test Lance"));

        // Cannon: D3+3 is 5 attacks on average, and one more for each 5 models. The squads have 10, 5 and 5 models.
        // 7 × 4/6 × 5/6 × 1 × 1 = 3.9;  6 × 4/6 × 5/6 × 5/6 × 2 = 5.6 (SV3+ at AP-3 is 6+)
        // 6 × 4/6 × 4/6 × 3/6 × 2 = 2.7;  5 × 4/6 × 2/6 × 5/6 × 2 = 1.9
        Assert.Equal([3.9, 5.6, 2.7, 1.9], Averages("Test Cannon - Calm"));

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
        var unit = ArmyListReader.Read(List, [DatasheetReader.Read(sheet)!]).Units[0];

        // 12 × (4/6 + 2/6) = 12 hits on a squad. T3: 12 × 5/6 × 5/6 = 8.3;  T4: 12 × 4/6 × 3/6 = 4;  T5: 12 × 4/6 × 2/6 = 2.7
        // A vehicle gets no extra hits: 8 × 2/6 × 3/6 = 1.3
        Assert.Equal([8.3, 4, 2.7, 1.3], Averages("Test Gatling", unit));

        // The hook may only attack the vehicle: 2 × 3/6 × 2/6 × 4/6 × 2 = 0.4
        Assert.Equal([0, 0, 0, 0.4], Averages("Test Hook", unit));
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
    [InlineData("BLAST", "24.05", "rolls 1 more dice.")]
    [InlineData("MADE UP", null, "no explanation yet")]
    public void Explains_a_printed_ability(string printed, string? rule, string means)
    {
        var keyword = KeywordLibrary.Explain(printed);

        Assert.Equal((printed, rule), (keyword.Name, keyword.Rule));
        Assert.Contains(means, keyword.Means);
    }

    /// <summary>Limits that a beginner would find out at the table, in the middle of an argument. Checked against the official rules v1.7.</summary>
    [Theory]
    [InlineData("DAMAGED 4", "subtract 1 from the hit rolls", "resta 1 a las tiradas para impactar")]
    [InlineData("BLAST 1", "can't aim it at a unit that is in combat", "no puedes apuntarle a una unidad trabada en combate")]
    [InlineData("CLEAVE 1", "If all its attacks go to one unit", "Si todos sus ataques van a una sola unidad")]
    [InlineData("HEAVY", "your own Shooting phase", "tu propia fase de Disparo")]
    [InlineData("INDIRECT FIRE", "Only a 6 hits", "Solo un 6 impacta")]
    [InlineData("STEALTH", "If every model in it has Stealth", "Si todas sus miniaturas tienen Stealth")]
    [InlineData("INFILTRATORS", "Every model in the unit needs Infiltrators", "Todas sus miniaturas necesitan Infiltrators")]
    [InlineData("DEEP STRIKE", "Every model in the unit needs Deep Strike", "Todas sus miniaturas necesitan Deep Strike")]
    [InlineData("SCOUTS 6\"", "Every model in the unit needs Scouts", "Todas sus miniaturas necesitan Scouts")]
    [InlineData("PISTOL", "at the enemies it is fighting", "contra los enemigos con los que pelea")]
    public void An_ability_names_its_limit(string printed, string english, string spanish)
    {
        Assert.Contains(english, KeywordLibrary.Explain(printed).Means);
        Assert.Contains(spanish, Helpers.In(Language.Spanish, () => KeywordLibrary.Explain(printed).Means));
    }
}
