using Api.Common;
using Api.Features.Armies;
using Api.Features.Stratagems;
using Api.Features.Training;
using Microsoft.Extensions.Logging.Abstractions;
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

        Assert.Equal(new Weapon("Test Gun - Fast", 24, 2, 3, 5, 1, 1) { RapidFire = 2 }, weapons["Test Gun - Fast"] with { Abilities = [] });
        Assert.Equal(new Weapon("Test Flamer", 12, 3, 0, 5, 0, 1) { Torrent = true, Blast = 2 }, weapons["Test Flamer"] with { Abilities = [] });
        Assert.Equal((1, 1, true), (weapons["Test Cannon"].Blast, weapons["Test Cannon"].SustainedHits, weapons["Test Cannon"].TwinLinked));
        Assert.Equal((true, null), (weapons["Test Beam"].Devastating, weapons["Test Beam"].Later));
        Assert.Equal(("D6", null), (weapons["Test Mortar"].RolledAttacks, weapons["Test Mortar"].Later));
        Assert.Equal(("D3", null), (weapons["Test Fist"].RolledDamage, weapons["Test Fist"].Later));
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
        Assert.False(Open("no-folder").Load().IsYours);
    }

    [Fact]
    public void Notes_about_the_army_drop_a_question_without_a_right_option()
    {
        var notes = ArmyNotes.Read("""
            { "steps": [
                { "title": "Good", "text": "x", "rule": "01", "ask": { "text": "?", "options": ["A", "B"], "answer": "A", "why": "x" } },
                { "title": "Broken", "text": "x", "rule": "01", "ask": { "text": "?", "options": ["A", "B"], "answer": "C", "why": "x" } } ] }
            """).Must();

        Assert.Equal([true, false], notes.Steps.Select(s => s.Ask is not null));
        Assert.Empty(notes.Stratagems);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{ not json")]
    [InlineData("""{ "steps": "text" }""")]
    [InlineData("""{ "steps": [ { "title": "No text and no rule" } ] }""")]
    [InlineData("""{ "steps": [ { "title": null, "text": "x", "rule": "01" } ] }""")]
    [InlineData("""{ "steps": [ { "title": "x", "text": "x", "rule": "01", "ask": { "text": "?", "options": null, "answer": "A", "why": "x" } } ] }""")]
    public void Notes_that_make_no_sense_are_an_error_and_not_an_exception(string json) =>
        Assert.Equal(ErrorKind.Unreadable, ArmyNotes.Read(json).MustFail().Kind);

    [Fact]
    public void Notes_follow_the_language_and_a_broken_file_is_skipped()
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            var faction = root.CreateSubdirectory("test");
            void Write(string file, string text) => File.WriteAllText(Path.Combine(faction.FullName, file), text);
            string Note(string title) => $$"""{ "steps": [ { "title": "{{title}}", "text": "x", "rule": "01" } ] }""";
            string Title(string language) => Helpers.In(language, () => Open(root.FullName).Load().Notes.Steps.Select(s => s.Title).SingleOrDefault() ?? "none");
            faction.CreateSubdirectory("army-lists");
            faction.CreateSubdirectory("datasheets");
            Write("army-lists/list.txt", $"{List}\n\nSecond Squad (1 Points)\n  • 1x Test Cannon\n  • 1x Test Blade\n");
            Write("datasheets/a.txt", Sheet);
            Write("datasheets/b.txt", Sheet.Replace("TEST SQUAD IN HEAVY PLATE", "SECOND SQUAD").Replace("D D3", "D 1").Replace("Test Fist", "Test Blade"));

            Write("army-notes.json", Note("English"));
            Assert.Equal(("English", "English"), (Title(Language.English), Title(Language.Spanish)));

            Write("army-notes.es.json", Note("Español"));
            Assert.Equal(("English", "Español"), (Title(Language.English), Title(Language.Spanish)));

            Write("army-notes.es.json", "{ broken");
            Assert.Equal("English", Title(Language.Spanish));

            Write("army-notes.json", "{ broken");
            Assert.Equal("none", Title(Language.English));
            Assert.True(Open(root.FullName).Load().IsYours);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    [Fact]
    public void A_pasted_list_uses_the_datasheets_of_every_faction_and_goes_before_the_file()
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            void Write(string file, string text)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(root.FullName, file))!);
                File.WriteAllText(Path.Combine(root.FullName, file), text);
            }

            string Named(string name) => Sheet.Replace("TEST SQUAD IN HEAVY PLATE", name).Replace("D D3", "D 1").Replace("Test Fist", "Test Blade");
            string Squad(string name) => $"{name} (50 Points)\n  • 1x Test Cannon\n  • 1x Test Blade\n";
            Write("one/datasheets/a.txt", Named("FIRST SQUAD"));
            Write("one/datasheets/b.txt", Named("SECOND SQUAD"));
            Write("two/datasheets/c.txt", Named("THIRD SQUAD"));
            Write("one/army-lists/list.txt", $"From the file (100 Points)\nForce One (2 Detachment Points)\n{Squad("First Squad")}{Squad("Second Squad")}");
            Write("one/army-notes.json", """{ "steps": [ { "title": "Only for Force One", "text": "x", "rule": "01" } ], "abilities": { "Test Shield": "Plain." } }""");
            var folder = Open(root.FullName);

            Assert.Equal("From the file", folder.Load().Name);

            var pasted = folder.Load($"Pasted (150 Points)\nForce Two (2 Detachment Points)\n{Squad("Third Squad")}{Squad("First Squad")}{Squad("Unknown Squad")}");
            Assert.Equal(("Pasted", true), (pasted.Name, pasted.IsYours));
            Assert.Equal(["Third Squad", "First Squad"], pasted.Units.Select(u => u.Name));

            // What we wrote about abilities is true for every list. Steps and stratagems belong to the detachments of the file.
            Assert.Equal("Plain.", pasted.Notes.Abilities["test shield"]);
            Assert.Empty(pasted.Notes.Steps);
            Assert.Single(folder.Load($"Pasted (100 Points)\nForce One (2 Detachment Points)\n{Squad("First Squad")}{Squad("Second Squad")}").Notes.Steps);

            // Too little to teach with: one known unit.
            var few = $"Pasted (50 Points)\n{Squad("First Squad")}";
            Assert.False(folder.Load(few).IsYours);
            Assert.Equal(["First Squad"], folder.LoadKnown(few).Units.Select(u => u.Name)); // its guide still opens
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    private static Opened Open(string folder) => new(folder);

    /// <summary>Reads the texts again every time, so a test can change a file in between.</summary>
    private sealed record Opened(string Root)
    {
        private readonly ArmyFolder _folder = new(NullLogger<ArmyFolder>.Instance);

        public Army Load(string? pasted = null) => _folder.Load(Helpers.TextsIn(Root), pasted);

        public Army LoadKnown(string? pasted) => _folder.LoadKnown(Helpers.TextsIn(Root), pasted);
    }

    [Theory]
    [InlineData("datasheets/a.txt")]
    [InlineData("datasheets/a.md")]
    public void A_datasheet_is_a_text_or_a_markdown_file(string file)
    {
        LibraryTexts texts = new([new($"test/{file}", Sheet), new("test/army-lists/list.txt", List), new("other/datasheets/b.md", "no sheet")]);
        ArmyFolder folder = new(NullLogger<ArmyFolder>.Instance);

        Assert.Single(folder.LoadKnown(texts, null).Units);
        Assert.Single(folder.DescribeFiles(texts, all: false).Sheets);
        Assert.Empty(folder.DescribeFiles(LibraryTexts.None, all: true).Sheets);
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
