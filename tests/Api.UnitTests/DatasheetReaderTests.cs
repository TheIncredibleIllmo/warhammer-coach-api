using Api.Features.Armies;
using Xunit;

namespace Api.UnitTests;

/// <summary>All units here are invented. Real datasheets never enter the repo.</summary>
public sealed class DatasheetReaderTests
{
    private const string BasicSheet = """
        DATASHEET: TEST PATROL

        ## STATS
        M 6" | T 4 | SV 3+ | W 2 | LD 6+ | OC 2

        ## RANGED WEAPONS
        - Test Carbine: Range 24" | A 2 | BS 3+ | S 4 | AP 0 | D 1

        ## KEYWORDS
        INFANTRY; BATTLELINE
        """;

    [Fact]
    public void Reads_a_sheet_with_windows_line_endings()
    {
        var crlf = BasicSheet.Replace("\r\n", "\n").Replace("\n", "\r\n");

        var unit = DatasheetReader.Read(crlf)!;

        Assert.Equal("Test Patrol", unit.Name);
        Assert.Equal(new Stats(6, 4, 3, 2, 6, 2), unit.Stats);
        Assert.Equal("Test Carbine", Assert.Single(unit.Weapons).Name);
        Assert.True(unit.Has("INFANTRY") && unit.Has("BATTLELINE"));
    }

    [Fact]
    public void Empty_text_returns_null() => Assert.Null(DatasheetReader.Read(""));

    [Fact]
    public void A_sheet_with_only_a_name_returns_null() => Assert.Null(DatasheetReader.Read("DATASHEET: TEST ONLY NAME"));

    [Fact]
    public void A_stat_line_with_one_missing_number_returns_null()
    {
        var sheet = BasicSheet.Replace("""M 6" | T 4 | SV 3+ | W 2 | LD 6+ | OC 2""", """M 6" | T 4 | SV 3+ | W 2 | LD 6+""");

        Assert.Null(DatasheetReader.Read(sheet));
    }

    [Fact]
    public void A_stat_line_with_a_dash_returns_null()
    {
        var sheet = BasicSheet.Replace("""M 6" """, "M - ");

        Assert.Null(DatasheetReader.Read(sheet));
    }

    [Fact]
    public void A_stat_line_with_a_number_far_too_big_for_int_returns_null()
    {
        var sheet = BasicSheet.Replace("W 2", "W 99999999999999999999");

        Assert.Null(DatasheetReader.Read(sheet));
    }

    [Fact]
    public void A_weapon_without_range_is_skipped_without_throwing()
    {
        var sheet = BasicSheet.Replace(
            """- Test Carbine: Range 24" | A 2 | BS 3+ | S 4 | AP 0 | D 1""",
            "- Test Carbine: A 2 | BS 3+ | S 4 | AP 0 | D 1");

        var unit = DatasheetReader.Read(sheet)!;

        Assert.Empty(unit.Weapons);
    }

    [Fact]
    public void A_torrent_weapon_with_na_skill_always_hits_and_is_ready()
    {
        var sheet = BasicSheet.Replace(
            """- Test Carbine: Range 24" | A 2 | BS 3+ | S 4 | AP 0 | D 1""",
            """- Test Torch [TORRENT]: Range 12" | A 3 | BS N/A | S 4 | AP 0 | D 1""");

        var weapon = Assert.Single(DatasheetReader.Read(sheet)!.Weapons);

        Assert.Equal(0, weapon.Skill);
        Assert.True(weapon.Torrent);
        Assert.Null(weapon.Later);
    }

    [Fact]
    public void A_weapon_with_na_skill_and_no_torrent_is_held_back_for_review()
    {
        var sheet = BasicSheet.Replace(
            """- Test Carbine: Range 24" | A 2 | BS 3+ | S 4 | AP 0 | D 1""",
            """- Test Sprayer: Range 12" | A 3 | BS N/A | S 4 | AP 0 | D 1""");

        var weapon = Assert.Single(DatasheetReader.Read(sheet)!.Weapons);

        Assert.Equal(0, weapon.Skill);
        Assert.False(weapon.Torrent);
        Assert.Contains("skill could not be read", weapon.Later);
    }

    [Fact]
    public void A_weapon_with_rolled_attacks_and_damage_keeps_the_printed_dice()
    {
        var sheet = BasicSheet.Replace(
            """- Test Carbine: Range 24" | A 2 | BS 3+ | S 4 | AP 0 | D 1""",
            """- Test Launcher: Range 36" | A D6+2 | BS 3+ | S 8 | AP -2 | D D3+1""");

        var weapon = Assert.Single(DatasheetReader.Read(sheet)!.Weapons);

        Assert.Equal(("D6+2", "D3+1"), (weapon.RolledAttacks, weapon.RolledDamage));
        Assert.Equal((0, 0), (weapon.Attacks, weapon.Damage));
        Assert.Null(weapon.Later);
    }

    [Theory]
    [InlineData("D8")]
    [InlineData("?")]
    public void Damage_nobody_can_read_has_no_lesson(string damage)
    {
        var sheet = BasicSheet.Replace("| D 1", $"| D {damage}");

        Assert.Contains("damage could not be read", Assert.Single(DatasheetReader.Read(sheet)!.Weapons).Later);
    }

    [Theory]
    [InlineData("D")]
    [InlineData("D8")]
    [InlineData("6D")]
    [InlineData("-")]
    [InlineData("?")]
    public void A_number_of_attacks_nobody_can_read_has_no_lesson(string attacks)
    {
        var sheet = BasicSheet.Replace("| A 2 |", $"| A {attacks} |");

        Assert.Contains("attacks could not be read", Assert.Single(DatasheetReader.Read(sheet)!.Weapons).Later);
    }

    [Fact]
    public void A_weapon_with_min_int_ap_does_not_throw()
    {
        var sheet = BasicSheet.Replace("AP 0", "AP -2147483648");

        var weapon = Assert.Single(DatasheetReader.Read(sheet)!.Weapons);

        Assert.Equal(0, weapon.Ap);
    }

    [Fact]
    public void A_sheet_with_no_weapons_returns_the_unit_with_an_empty_weapon_list()
    {
        var sheet = """
            DATASHEET: TEST BANNER

            ## STATS
            M 6" | T 4 | SV 3+ | W 3 | LD 6+ | OC 1

            ## KEYWORDS
            INFANTRY
            """;

        var unit = DatasheetReader.Read(sheet)!;

        Assert.Equal("Test Banner", unit.Name);
        Assert.Empty(unit.Weapons);
    }

    [Fact]
    public void Missing_keywords_leave_the_keyword_list_empty()
    {
        var sheet = """
            DATASHEET: TESTSCOUT

            ## STATS
            M 7" | T 3 | SV 4+ | W 1 | LD 7+ | OC 1
            """;

        var unit = DatasheetReader.Read(sheet)!;

        Assert.Empty(unit.Keywords);
    }

    [Fact]
    public void Lower_case_keywords_are_matched_in_upper_case()
    {
        var sheet = BasicSheet.Replace("INFANTRY; BATTLELINE", "infantry; battleline");

        var unit = DatasheetReader.Read(sheet)!;

        Assert.True(unit.Has("INFANTRY") && unit.Has("BATTLELINE"));
    }

    [Fact]
    public void Invulnerable_save_is_read_when_present_and_even_with_a_check_note()
    {
        var sheet = $"{BasicSheet}\n\n## INVULNERABLE SAVE\n4+   <-- CHECK";

        var unit = DatasheetReader.Read(sheet)!;

        Assert.Equal(4, unit.Stats.Invulnerable);
    }

    [Fact]
    public void Invulnerable_save_is_null_when_absent_or_unreadable()
    {
        Assert.Null(DatasheetReader.Read(BasicSheet)!.Stats.Invulnerable);
        Assert.Null(DatasheetReader.Read($"{BasicSheet}\n\n## INVULNERABLE SAVE\n99999999999999999999+")!.Stats.Invulnerable);
    }

    [Fact]
    public void The_same_weapon_listed_twice_keeps_both_entries()
    {
        var line = """- Test Carbine: Range 24" | A 2 | BS 3+ | S 4 | AP 0 | D 1""";
        var sheet = BasicSheet.Replace(line, $"{line}\n{line}");

        var unit = DatasheetReader.Read(sheet)!;

        Assert.Equal(2, unit.Weapons.Count);
        Assert.All(unit.Weapons, w => Assert.Equal("Test Carbine", w.Name));
    }

    [Fact]
    public void Duplicate_section_headings_do_not_throw()
    {
        var sheet = $"{BasicSheet}\n\n## keywords\nVEHICLE";

        var unit = DatasheetReader.Read(sheet)!;

        Assert.Equal("Test Patrol", unit.Name);
        Assert.True(unit.Has("INFANTRY"));
    }

    [Fact]
    public void Long_runs_of_spaces_and_odd_bullets_do_not_throw()
    {
        var spaces = new string(' ', 40);
        var sheet = $"""
            DATASHEET: TEST ODD FORMAT

            ## STATS
            M 6" | T 4 | SV 3+ | W 2 | LD 6+ | OC 2

            ## RANGED WEAPONS
            - Test Rifle{spaces}: Range 24" | A 1 | BS 3+ | S 4 | AP 0 | D 1
            ■ Not a dash weapon: Range 12" | A 1 | BS 3+ | S 4 | AP 0 | D 1

            ## WARGEAR OPTIONS
            ▪ Swap Test Rifle for Test Blade.
            ◦ Second odd bullet.

            ## KEYWORDS
            infantry;{spaces}battleline
            """;

        var unit = DatasheetReader.Read(sheet)!;

        Assert.Equal("Test Odd Format", unit.Name);
        Assert.Equal("Test Rifle", Assert.Single(unit.Weapons).Name);
        Assert.True(unit.Has("INFANTRY") && unit.Has("BATTLELINE"));
    }
}
