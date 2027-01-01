using Api.Common;
using Api.Features.Armies;
using Api.Features.Codex;
using Api.Features.Stratagems;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Api.UnitTests;

/// <summary>An invented codex of a tea shop. Nothing here is from a real one.</summary>
public sealed class CodexTests
{
    private const string Codex = """
        # TEA CODEX
        Source: nobody's book.

        ## SHOP RULES   [PAGE_1]

        OPENING HOURS
        The shop is open.

        Except at night.


        ## GREEN LEAF CIRCLE   (Unique: Leaf)   [PAGE_2, page 12]

        Detachment rule, SLOW BREW: Friendly LEAF units may wait.

        Enhancements
        - Golden Spoon: LEAF model only. Stirs twice: once left, once right.

        Stratagems
        CUP OF THE MORNING, 1CP
        When: Your Command phase.
        Target: One friendly LEAF unit.
        Effect: It drinks.


        ## BLACK POT GUILD   [PAGE_3]

        Detachment rule, HOT WATER: Friendly POT units are warm.

        Enhancements
        - Iron Lid: POT model only. Keeps the steam in.
        - Long Spout: POT model only. Pours far.

        Stratagems
        STEAM-POWERED WHISTLE, 2CP (cut off)
        When: Your Shooting phase.
        Target: One friendly POT unit.
        Effect: It whistles.

        LAST DROP, CP (cut off)
        When: Fight phase.
        Target: One friendly POT unit.
        Effect: It pours (see Hot Water).


        ## SPARE KETTLES   [PAGE_4]

        Detachment rule, TWO KETTLES: There is one more.

        Enhancements

        Stratagems
        HALF A PAGE, 1CP
        When: Your turn.
        """;

    private const string Points = """
        # POINTS

        ## Units in the list (980 of 1000)
        Iron Lid: 999

        ## Enhancements, Black Pot Guild
        Iron Lid: 20
        """;

    private static readonly Stratagem Whistle = new("whistle", "Steam-powered Whistle", 2, Stratagem.YourTurn, "Shooting", 1, "Black Pot Guild")
    {
        Does = "Makes noise.",
        Moment = "It is too quiet",
        Tip = "Cover your ears.",
        Needs = ["INFANTRY"],
    };

    private static readonly Army Army = PracticeArmy.Army with
    {
        Faction = "tea",
        Detachments = ["Black Pot Guild", "Unknown Guild", "green leaf circle"],
        Notes = new([], [Whistle])
        {
            Abilities = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["Hot Water"] = "Your pots stay warm.", ["Iron Lid"] = "No steam gets out." },
            Examples = new Dictionary<string, GetUnit.Example>(StringComparer.OrdinalIgnoreCase) { ["Hot Water"] = new("A pot is warm after five minutes.") },
        },
    };

    private static LibraryTexts Texts(params (string Name, string Body)[] files) => new(files.Select(f => new LibraryText(f.Name, f.Body)));

    private static GetCodex.Response Read(string codex = Codex) => CodexReader.For(Army, Texts(
        ("coffee/5-codex-detachments.md", "## COFFEE   [X]\n\nDetachment rule, NO: No.\n\nEnhancements\n\nStratagems\n"),
        ("tea/4-old-detachments.txt", "Old."),
        ("tea/5-codex-detachments.md", codex),
        ("tea/5a-points.md", Points)));

    private static GetCodex.Detachment Pot => Read().Detachments[0];

    [Fact]
    public void Your_detachments_come_first_in_the_order_of_your_list_then_the_rest_of_the_book()
    {
        Assert.Equal([("Black Pot Guild", true), ("Green Leaf Circle", true), ("Spare Kettles", false)],
            Read().Detachments.Select(d => (d.Name, d.Yours)));
    }

    [Fact]
    public void A_rule_has_the_printed_text_our_words_and_our_example()
    {
        Assert.Equal(("Hot Water", "Your pots stay warm.", "Friendly POT units are warm."), (Pot.Rule.Name, Pot.Rule.Means, Pot.Rule.Text));
        Assert.Equal("A pot is warm after five minutes.", Pot.Rule.Example?.Text);
        Assert.Empty(Pot.Rule.Weapons);
        Assert.Null(Read().Detachments[1].Rule.Means);
    }

    [Fact]
    public void An_enhancement_has_its_points_only_from_its_own_detachment()
    {
        Assert.Equal([("Iron Lid", "No steam gets out.", 20), ("Long Spout", null, null)],
            Pot.Enhancements.Select(e => (e.Explained.Name, e.Explained.Means, e.Points)));
        Assert.Equal("LEAF model only. Stirs twice: once left, once right.", Assert.Single(Read().Detachments[1].Enhancements).Explained.Text);
    }

    [Fact]
    public void A_stratagem_is_shown_as_printed_and_says_when_its_cost_is_not_certain()
    {
        Assert.Equal([("Steam-Powered Whistle", 2, false), ("Last Drop", null, false)], Pot.Stratagems.Select(s => (s.Name, s.Cost, s.Certain)));
        var morning = Assert.Single(Read().Detachments[1].Stratagems);
        Assert.Equal(("Cup of the Morning", 1, true), (morning.Name, morning.Cost, morning.Certain));
        Assert.Equal(("Your Command phase.", "One friendly LEAF unit.", "It drinks."), (morning.When, morning.Target, morning.Effect));
    }

    [Fact]
    public void A_stratagem_with_a_note_has_our_advice_and_the_units_that_can_use_it()
    {
        var expected = ListStratagems.Advise(Whistle, Army);
        Assert.NotEmpty(expected.Units);
        var advice = Pot.Stratagems[0].Advice;
        Assert.Equal((Whistle, expected.Usable), (advice?.Stratagem, advice?.Usable));
        Assert.Equal(expected.Units, advice?.Units);
        Assert.Null(Pot.Stratagems[1].Advice);
    }

    [Fact]
    public void Half_a_stratagem_is_left_out()
    {
        Assert.Empty(Read().Detachments[2].Stratagems);
        Assert.Empty(Read().Detachments[2].Enhancements);
    }

    [Fact]
    public void What_is_no_detachment_is_an_army_rule_with_its_paragraphs()
    {
        var section = Assert.Single(Read().ArmyRules);
        Assert.Equal(("Shop Rules", "OPENING HOURS\nThe shop is open.\n\nExcept at night."), (section.Name, section.Text));
    }

    [Fact]
    public void Windows_line_ends_change_nothing()
    {
        Assert.Equivalent(Read(), Read(Codex.ReplaceLineEndings("\r\n")), strict: true);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("coffee-to-go")]
    public void Without_a_codex_there_is_nothing(string? faction)
    {
        var codex = CodexReader.For(Army with { Faction = faction }, Texts(("tea/5-codex-detachments.md", Codex)));
        Assert.Empty(codex.Detachments);
        Assert.Empty(codex.ArmyRules);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Pasted (50 Points)\n\nLeaf Circle (1 Detachment Points)\n\nBrewer (25 Points)\n• 1x Ladle\n\nWaiter (25 Points)\n• 1x Tray Gun")]
    public void The_army_knows_its_faction_and_its_detachments(string? pasted)
    {
        const string list = "Mine (50 Points)\n\nBlack Pot Guild and Leaf Circle (2 Detachment Points)\n\nBrewer (25 Points)\n• 1x Ladle\n\nWaiter (25 Points)\n• 1x Tray Gun";
        const string stats = "## STATS\nM 6\" | T 4 | SV 3+ | W 2 | LD 6+ | OC 1\n\n";
        var army = new ArmyFolder(NullLogger<ArmyFolder>.Instance).Load(Texts(
            ("tea/army-lists/list.txt", list),
            ("tea/datasheets/brewer.md", $"DATASHEET: BREWER\n\n{stats}## MELEE WEAPONS\n- Ladle: Range Melee | A 2 | WS 3+ | S 4 | AP 0 | D 1\n\n## KEYWORDS\nINFANTRY"),
            ("tea/datasheets/waiter.md", $"DATASHEET: WAITER\n\n{stats}## RANGED WEAPONS\n- Tray Gun: Range 18\" | A 2 | BS 3+ | S 4 | AP 0 | D 1\n\n## KEYWORDS\nINFANTRY")), pasted);
        Assert.True(army.IsYours);
        Assert.Equal("tea", army.Faction);
        Assert.Equal(pasted is null ? ["Black Pot Guild", "Leaf Circle"] : ["Leaf Circle"], army.Detachments);
    }
}
