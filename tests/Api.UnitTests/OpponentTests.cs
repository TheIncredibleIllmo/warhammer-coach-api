using Api.Common;
using Api.Features.Armies;
using Api.Features.Opponents;
using Xunit;
using static Api.Features.Opponents.GetOpponent;

namespace Api.UnitTests;

/// <summary>Enemy armies, all invented. Real datasheets never enter the repo.</summary>
public sealed class OpponentTests
{
    private const string CrewSheet = """
        DATASHEET: DOCK CREW

        ## STATS
        M 6" | T 4 | SV 5+ | W 1 | LD 7+ | OC 2

        ## RANGED WEAPONS
        - Flare Gun: Range 12" | A 1 | BS 5+ | S 4 | AP 0 | D 1

        ## ABILITIES
        Wet Boots: This unit leaves puddles.

        ## KEYWORDS
        INFANTRY
        """;

    private const string CrewList = """
        Dock Strike (100 Points)

        Incursion (1,000 Points)

        Dock Crew (100 Points)
          • 10x Docker
             ◦ 10x Flare Gun
        """;

    private static LibraryTexts Texts(params (string Name, string Body)[] texts) => new(texts.Select(t => new LibraryText(t.Name, t.Body)));

    private static readonly (string, string)[] Dock =
        [("opponents/dockers/army-lists/list.txt", CrewList), ("opponents/dockers/datasheets/dock-crew.md", CrewSheet)];

    private static Enemy EnemyOf(Unit unit, params Unit[] yours) =>
        EnemyGuide.For(new("test", "Test", [unit]) { Plays = "Tests." }, new Army("Yours", true, yours)).Units.Single();

    private static readonly Weapon Gun = new("Gun", 24, 6, 3, 4, 0, 1); // 6 dice, hits on 3+
    private static readonly Unit Squad = new("Squad", 5, new(6, 4, 3, 2, 6, 2)) { Weapons = [Gun], Keywords = ["INFANTRY"] };
    private static readonly Unit Crowd = new("Crowd", 10, new(6, 4, 7, 1, 7, 1)) { Keywords = ["INFANTRY"] }; // no save at all

    [Fact]
    public void An_enemy_army_is_read_from_its_own_folder()
    {
        var dockers = Assert.Single(OpponentFolder.Load(Texts(Dock)));

        Assert.Equal(("dockers", "Dock Strike", true), (dockers.Id, dockers.Name, dockers.IsReal));
        Assert.NotEmpty(dockers.Plays);
        var crew = Assert.Single(dockers.Units);
        Assert.Equal(("Dock Crew", 10, "dockers:dock-crew"), (crew.Name, crew.Models, dockers.TargetId(crew)));
        Assert.Equal(10, Assert.Single(crew.Weapons).Count);
    }

    [Fact]
    public void A_folder_without_a_readable_unit_is_left_out()
    {
        var opponents = OpponentFolder.Load(Texts([.. Dock, ("opponents/ghosts/army-lists/list.txt", CrewList), ("opponents/nobody/datasheets/dock-crew.md", CrewSheet)]));

        Assert.Equal(["dockers"], opponents.Select(o => o.Id));
    }

    [Fact]
    public void Without_enemy_texts_there_is_the_practice_opponent()
    {
        var practice = Assert.Single(OpponentFolder.Load(LibraryTexts.None));

        Assert.False(practice.IsReal);
    }

    [Fact]
    public void Enemies_never_join_the_players_army()
    {
        var folder = new ArmyFolder(Microsoft.Extensions.Logging.Abstractions.NullLogger<ArmyFolder>.Instance);

        Assert.False(folder.LoadKnown(Texts(Dock), null).IsYours);
        Assert.False(folder.LoadKnown(Texts(Dock), CrewList).IsYours); // not even when the pasted list names them
    }

    [Fact]
    public void Every_practice_enemy_shows_another_danger()
    {
        var guide = EnemyGuide.For(PracticeOpponent.Opponent, PracticeArmy.Army);

        Assert.Equal([Danger.Leader, Danger.Crowd, Danger.Big, Danger.FarShot, Danger.Fast, Danger.Tough], guide.Units.Select(u => u.Danger));
        Assert.Equal([null, null, "T", null, "M", "W"], guide.Units.Select(u => u.Lit));
        Assert.Equal(6, guide.Units.Select(u => u.WatchOut).Distinct().Count());
        Assert.Equal("practice:tide-crew", guide.Units[1].Id);
        Assert.Equal((20, 20), (guide.Units[1].Models, guide.Units[1].Wounds));
        Assert.Equal(["Sea Legs"], guide.Units[1].Abilities);
        Assert.Equal(["M", "T", "SV", "INV", "W", "LD", "OC"], guide.Units[5].Stats.Select(s => s.Label));
    }

    [Fact]
    public void A_far_gun_counts_only_when_the_unit_carries_it_and_from_36_inches()
    {
        Unit With(int range, int count) => Squad with { Weapons = [Gun with { Range = range, Count = count }] };

        Assert.Equal(Danger.FarShot, EnemyOf(With(36, 1)).Danger);
        Assert.Equal(Danger.Tough, EnemyOf(With(35, 1)).Danger);
        Assert.Equal(Danger.Tough, EnemyOf(With(36, 0)).Danger);
    }

    [Theory]
    [InlineData(10, 1, 8, Danger.Crowd)]
    [InlineData(9, 1, 8, Danger.Tough)]
    [InlineData(10, 2, 8, Danger.Tough)]
    [InlineData(10, 1, 9, Danger.Fast)]
    public void The_limits_of_a_crowd_and_of_a_fast_unit(int models, int wounds, int move, Danger danger) =>
        Assert.Equal(danger, EnemyOf(new Unit("X", models, new(move, 4, 4, wounds, 7, 1)) { Keywords = ["INFANTRY"] }).Danger);

    [Fact]
    public void A_character_that_cannot_join_a_squad_is_not_a_leader()
    {
        var loner = new Unit("Loner", 1, new(6, 4, 4, 5, 7, 1)) { Keywords = ["CHARACTER"] };

        Assert.Equal(Danger.Tough, EnemyOf(loner).Danger);
    }

    [Fact]
    public void The_answer_says_how_many_wounds_it_takes_on_average()
    {
        // 6 dice, 4 hit, 2 wound, nothing saves: 2 wounds.
        var answer = Assert.Single(EnemyOf(Crowd, Squad).Answers);

        Assert.Equal(("squad", "Squad", false, 2, "Gun"), (answer.Unit, answer.Name, answer.Melee, answer.Wounds, answer.Weapon));
        Assert.Empty(answer.NotCounted);
        Assert.Equal(GetPlan.Role.Hold, answer.Role);
    }

    [Fact]
    public void The_enemy_shows_the_weapons_it_carries_and_rolled_numbers_as_printed()
    {
        var far = new Weapon("Cannon", 48, 0, 4, 9, 2, 0) { RolledAttacks = "D6", RolledDamage = "D3+1" };
        var enemy = EnemyOf(Crowd with { Weapons = [far, new("Knife", 0, 2, 4, 3, 0, 1) { Count = 10 }, new("Spare", 12, 1, 4, 4, 0, 1) { Count = 0 }] });

        Assert.Equal(
            [
                new("Cannon", false) { Count = 1, Range = 48, Attacks = "D6", Strength = 9, Ap = 2, Damage = "D3+1" },
                new("Knife", true) { Count = 10, Range = 0, Attacks = "2", Strength = 3, Ap = 0, Damage = "1" },
            ], enemy.Weapons);
    }

    [Fact]
    public void Damage_that_rounds_to_nothing_is_not_called_one_wound()
    {
        var tank = new Unit("Tank", 1, new(8, 12, 2, 12, 7, 1)) { Keywords = ["VEHICLE"] };

        Assert.Equal(0, Assert.Single(EnemyOf(tank, Squad with { Weapons = [Gun with { Count = 1, Attacks = 1, Ap = 0 }] }).Answers).Wounds);
    }

    [Fact]
    public void An_answer_never_takes_more_wounds_than_the_enemy_has() =>
        Assert.Equal(10, Assert.Single(EnemyOf(Crowd, Squad with { Weapons = [Gun with { Attacks = 90 }] }).Answers).Wounds);

    [Fact]
    public void Characters_are_not_sent_alone()
    {
        var hero = Squad with { Name = "Hero", Models = 1, Weapons = [Gun with { Attacks = 30 }], Keywords = ["CHARACTER"] };

        Assert.Equal("Squad", Assert.Single(EnemyOf(Crowd, hero, Squad).Answers).Name);
        Assert.Empty(EnemyOf(Crowd, hero).Answers);
    }

    [Fact]
    public void The_second_unit_is_shown_only_when_an_ability_could_change_the_order()
    {
        Unit Second(int attacks, params string[] abilities) => Squad with { Name = "Second", Weapons = [Gun with { Attacks = attacks, Abilities = abilities }] };

        Assert.Equal(["Squad", "Second"], EnemyOf(Crowd, Second(3, "MELTA 2"), Squad).Answers.Select(a => a.Name)); // exactly half
        Assert.Equal(["MELTA 2"], EnemyOf(Crowd, Second(3, "MELTA 2"), Squad).Answers[1].NotCounted);
        Assert.Single(EnemyOf(Crowd, Second(2, "MELTA 2"), Squad).Answers); // far behind
        Assert.Single(EnemyOf(Crowd, Second(5), Squad).Answers); // nothing was left out
    }

    [Theory]
    [InlineData("ANTI-FLY 2+", false)]
    [InlineData("ANTI-INFANTRY 4+", true)]
    [InlineData("LETHAL HITS: MONSTER/VEHICLE", false)]
    [InlineData("LETHAL HITS: NON-MONSTER/VEHICLE", true)]
    public void An_ability_that_cannot_work_on_this_enemy_is_not_named(string ability, bool named)
    {
        var answer = Assert.Single(EnemyOf(Crowd, Squad with { Weapons = [Gun with { Abilities = [ability] }] }).Answers);

        Assert.Equal(named ? [ability] : [], answer.NotCounted);
    }

    [Fact]
    public void The_page_of_an_army_says_the_same_about_it_as_the_list() =>
        Assert.Equal(PracticeOpponent.Opponent.Plays, EnemyGuide.For(PracticeOpponent.Opponent, PracticeArmy.Army).Plays);

    [Fact]
    public void A_weapon_without_a_lesson_gives_no_lesson_to_open()
    {
        var answer = Assert.Single(EnemyOf(Crowd, Squad with { Weapons = [Gun with { Later = "Not yet." }] }).Answers);

        Assert.Null(answer.Weapon);
    }

    [Fact]
    public void A_weapon_against_monsters_works_on_an_enemy_monster()
    {
        var hunter = Squad with { Weapons = [Gun with { Abilities = ["HUNTER: MONSTER/VEHICLE"] }] };
        var beast = new Unit("Beast", 1, new(8, 4, 7, 10, 7, 4)) { Keywords = ["MONSTER"] };

        Assert.Equal(2, Assert.Single(EnemyOf(beast, hunter).Answers).Wounds);
        Assert.Empty(EnemyOf(Crowd, hunter).Answers);
    }

    [Fact]
    public void Both_languages_say_the_same_with_the_same_numbers()
    {
        Response Build() => EnemyGuide.For(PracticeOpponent.Opponent, PracticeArmy.Army);
        var (english, spanish) = (Helpers.In(Language.English, Build), Helpers.In(Language.Spanish, Build));

        Assert.Equal(english.Units.Select(u => (u.Danger, u.Wounds, u.Answers.Count)), spanish.Units.Select(u => (u.Danger, u.Wounds, u.Answers.Count)));
        Assert.All(english.Units.Zip(spanish.Units), pair => Assert.NotEqual(pair.First.WatchOut, pair.Second.WatchOut));
    }
}
