using Api.Features.Armies;
using Api.Features.Stratagems;
using Api.Features.Training;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace Api.UnitTests;

/// <summary>All units here are invented. Real datasheets never enter the repo.</summary>
public sealed class ArmyTests
{
    private const string Sheet = """
        DATASHEET: TEST SQUAD IN HEAVY PLATE

        ## STATS
        M 5" | T 6 | SV 2+ | W 3 | LD 6+ | OC 1

        ## INVULNERABLE SAVE
        4+

        ## CORE ABILITIES
        Deep Strike

        ## RANGED WEAPONS
        - Test Gun - Fast [ASSAULT, RAPID FIRE 2]: Range 24" | A 2 | BS 3+ | S 5 | AP -1 | D 1
        - Test Gun - Slow [HEAVY]: Range 24" | A 1 | BS 3+ | S 6 | AP -1 | D 2
        - Test Flamer [BLAST 2, TORRENT]: Range 12" | A 3 | BS - | S 5 | AP 0 | D 1
        - Test Cannon [BLAST, SUSTAINED HITS 1, TWIN-LINKED]: Range 36" | A 6 | BS 3+ | S 6 | AP -2 | D 1
        - Test Beam [DEVASTATING WOUNDS]: Range 24" | A 4 | BS 3+ | S 6 | AP -2 | D 2
        - Test Mortar: Range 48" | A D6 | BS 3+ | S 5 | AP 0 | D 1

        ## MELEE WEAPONS
        - Test Fist: Range Melee | A 3 | WS 3+ | S 8 | AP -2 | D D3

        ## KEYWORDS
        INFANTRY; CHARACTER
        """;

    private const string List = """
        My test list (980 Points)

        Test Squad in Heavy Plate (190 Points)
          • 4x Trooper
             ◦ 1x Test Cannon
             ◦ 3x Test Gun
          • 1x Leader
             ◦ 1x Test Gun

        Unknown Unit (100 Points)
          • 1x Something
        """;

    [Fact]
    public void Reads_the_numbers_and_keywords_of_a_datasheet()
    {
        var unit = DatasheetReader.Read(Sheet)!;

        Assert.Equal(("Test Squad in Heavy Plate", "test-squad-in-heavy-plate", "heavy"), (unit.Name, unit.Id, unit.Kind));
        Assert.Equal(new Stats(5, 6, 2, 3, 6, 1, Invulnerable: 4), unit.Stats);
        Assert.True(unit.Has("CHARACTER") && unit.Has("DEEP STRIKE"));
    }

    [Fact]
    public void Reads_weapons_and_says_which_ones_have_no_lesson_yet()
    {
        var weapons = DatasheetReader.Read(Sheet)!.Weapons.ToDictionary(w => w.Name);

        Assert.Equal(new Weapon("Test Gun - Fast", 24, 2, 3, 5, 1, 1) { RapidFire = 2 }, weapons["Test Gun - Fast"]);
        Assert.Equal(new Weapon("Test Flamer", 12, 3, 0, 5, 0, 1) { Torrent = true, Blast = 2 }, weapons["Test Flamer"]);
        Assert.Equal((1, 1, true), (weapons["Test Cannon"].Blast, weapons["Test Cannon"].SustainedHits, weapons["Test Cannon"].TwinLinked));
        Assert.Contains("DEVASTATING WOUNDS", weapons["Test Beam"].Later);
        Assert.Contains("attacks is rolled", weapons["Test Mortar"].Later);
        Assert.Contains("damage is rolled", weapons["Test Fist"].Later);
    }

    [Fact]
    public void A_sheet_without_readable_numbers_is_skipped() => Assert.Null(DatasheetReader.Read("DATASHEET: X\n\nCHECK the photo"));

    [Fact]
    public void The_list_decides_how_many_models_and_weapons_there_are()
    {
        var army = ArmyListReader.Read(List, [DatasheetReader.Read(Sheet)!]);
        var unit = Assert.Single(army.Units);

        Assert.Equal("My test list", army.Name);
        Assert.Equal(5, unit.Models);
        // "Test Gun" covers both of its profiles. Weapons that nobody carries are gone.
        Assert.Equal([("Test Gun - Fast", 4), ("Test Gun - Slow", 4), ("Test Cannon", 1)], unit.Weapons.Select(w => (w.Name, w.Count)));
    }

    [Fact]
    public void Without_files_the_practice_army_steps_in()
    {
        var folder = new ArmyFolder(new ConfigurationBuilder().AddInMemoryCollection([new("Army:Folder", "no-folder")]).Build());

        Assert.False(folder.Load().IsYours);
    }

    [Fact]
    public void Notes_about_the_army_drop_a_question_without_a_right_option()
    {
        var notes = ArmyNotes.Read("""
            { "steps": [
                { "title": "Good", "text": "x", "rule": "01", "ask": { "text": "?", "options": ["A", "B"], "answer": "A", "why": "x" } },
                { "title": "Broken", "text": "x", "rule": "01", "ask": { "text": "?", "options": ["A", "B"], "answer": "C", "why": "x" } } ] }
            """);

        Assert.Equal([true, false], notes.Steps.Select(s => s.Ask is not null));
        Assert.Empty(notes.Stratagems);
    }

    [Fact]
    public void A_stratagem_names_the_units_that_can_use_it()
    {
        var army = PracticeArmy.Army;
        var smoke = ListStratagems.Advise(Stratagem.All.Single(s => s.Id == "smokescreen"), army);
        var reroll = ListStratagems.Advise(Stratagem.All.Single(s => s.Id == "command-reroll"), army);

        Assert.True(smoke.Usable);
        Assert.Equal(["Iron Walker"], smoke.Units);
        Assert.True(reroll.Usable);
        Assert.Empty(reroll.Units);
    }

    [Theory]
    [InlineData("wound-5-4", "Heavy Rifle (Shield Squad)", "Line Squad")] // S 5 and T 4 are both in the practice army
    [InlineData("wound-3-6", null, null)] // nobody has S 3 or T 6
    [InlineData("save-2-1-4", "Long Rifle (Line Squad)", "Shield Squad")]
    public void Cards_borrow_units_with_exactly_these_numbers(string key, string? weapon, string? target)
    {
        var facts = Casting.Cast(CardLibrary.Cards[key], PracticeArmy.Army);

        Assert.Equal(weapon, facts.Single(f => f.Label is "Strength" or "AP").Of);
        Assert.All(facts.Where(f => f.Label is "Toughness" or "Save" or "Invulnerable"), f => Assert.Equal(target, f.Of));
    }
}
