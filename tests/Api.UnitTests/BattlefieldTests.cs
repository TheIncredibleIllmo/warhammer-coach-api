using System.Text;
using Api.Common;
using Api.Features.Armies;
using Api.Features.Battlefield;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Api.UnitTests;

/// <summary>Missions of an invented tea shop. Nothing here is from a real card.</summary>
public sealed class BattlefieldTests
{
    private const string English = """
        {
          "names": { "Brew and Serve": "Brew and Serve" },
          "matchups": [
            {
              "yours": "Brew and Serve", "opponent": "Spill the Milk", "mission": "Full Pot",
              "scoring": [{ "when": "End of your turn", "what": "You hold the kettle.", "points": "3" }],
              "example": { "text": "You hold the kettle twice: 6 points." },
              "tables": [
                { "deployment": "Long Counter", "map": "tables/brew/long-1.png", "home": [10, 14] },
                { "deployment": "Round Table", "map": "tables/brew/round-2.png", "home": [22, 30] },
                { "deployment": "No Numbers", "map": "tables/brew/none-3.png" },
                { "deployment": "Off The Table", "map": "tables/brew/off-4.png", "home": [45, 14] }
              ]
            },
            { "yours": "Somebody Else", "opponent": "Spill the Milk", "mission": "Not Yours", "scoring": [], "tables": [{ "deployment": "X", "map": "tables/else/x.png" }] }
          ],
          "secondaries": [{ "name": "Clean Cups", "means": "Wash up.", "scoring": [{ "when": "End of a turn", "what": "A cup is clean.", "points": "2 for each" }] }]
        }
        """;

    private static readonly string Spanish = English.Replace("\"Brew and Serve\": \"Brew and Serve\"", "\"Brew and Serve\": \"Preparar y servir\"").Replace("Full Pot", "Tetera llena");

    private static readonly Army Army = PracticeArmy.Army with { Disposition = "brew and serve" };

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private sealed class Shelf(params (string Name, string Body)[] files) : ILibrarySource
    {
        public List<string> Opened { get; } = [];

        public Task<Result<IReadOnlyList<LibraryFile>>> ListAsync(CancellationToken ct) =>
            Task.FromResult(Result.Ok<IReadOnlyList<LibraryFile>>([.. files.Select(f => new LibraryFile(f.Name, "1"))]));

        public Task<Result<byte[]>> ReadAsync(string name, CancellationToken ct)
        {
            Opened.Add(name);
            return Task.FromResult(Result.Ok(Encoding.UTF8.GetBytes(files.Single(f => f.Name == name).Body)));
        }
    }

    private static BattlefieldBook Book(Shelf shelf) => new(new Library(shelf, TimeProvider.System, NullLogger<Library>.Instance));

    private static BattlefieldBook Book(string english = English, string spanish = "{}") => Book(new Shelf(
        ("core-rules/battlefield.json", english), ("core-rules/battlefield.es.json", spanish)));

    [Fact]
    public async Task Shows_only_the_matchups_of_the_players_own_plan()
    {
        var field = await Book().ForAsync(Army, Ct);
        Assert.Equal("Brew and Serve", field.Disposition);
        var matchup = Assert.Single(field.Matchups);
        Assert.Equal(("Spill the Milk", "Full Pot"), (matchup.Opponent, matchup.Mission));
        Assert.Equal(new GetBattlefield.Score("End of your turn", "You hold the kettle.", "3"), Assert.Single(matchup.Scoring));
        Assert.Equal("You hold the kettle twice: 6 points.", matchup.Example?.Text);
        Assert.Equal(("Clean Cups", "Wash up."), (Assert.Single(field.Secondaries).Name, field.Secondaries[0].Means));
    }

    [Fact]
    public async Task Measures_from_the_home_objective_to_the_middle_and_gives_no_number_without_a_position()
    {
        var tables = Assert.Single((await Book().ForAsync(Army, Ct)).Matchups).Tables;
        Assert.Equal([("long-1", 20), ("round-2", 0), ("none-3", null), ("off-4", null)], tables.Select(t => (t.Map, t.HomeDistance)));
        Assert.Empty(tables[2].Reach);
        Assert.Empty(tables[3].Reach);
    }

    [Theory]
    [InlineData(5, 4)]
    [InlineData(6, 4)]
    [InlineData(10, 2)]
    [InlineData(20, 1)]
    [InlineData(25, 1)]
    public async Task Counts_the_moves_a_unit_needs_at_least(int move, int moves)
    {
        var unit = Army.Units[0] with { Stats = Army.Units[0].Stats with { Move = move } };
        var field = await Book().ForAsync(Army with { Units = [unit, unit] }, Ct);
        Assert.Equal([new GetBattlefield.Reach(unit.Name, move, moves)], field.Matchups[0].Tables[0].Reach);
    }

    [Fact]
    public async Task A_unit_that_cannot_move_gets_no_number()
    {
        var unit = Army.Units[0] with { Stats = Army.Units[0].Stats with { Move = 0 } };
        Assert.Empty((await Book().ForAsync(Army with { Units = [unit] }, Ct)).Matchups[0].Tables[0].Reach);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Water the Plants")]
    public async Task An_unknown_plan_has_no_matchups_but_keeps_the_secondaries(string? plan)
    {
        var field = await Book().ForAsync(Army with { Disposition = plan }, Ct);
        Assert.Null(field.Disposition);
        Assert.Empty(field.Matchups);
        Assert.Single(field.Secondaries);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{ broken")]
    [InlineData("""{ "matchups": [{ "yours": "Brew and Serve" }] }""")]
    public async Task A_broken_file_counts_as_no_file(string json)
    {
        var field = await Book(json).ForAsync(Army, Ct);
        Assert.Equal((null, 0, 0), (field.Disposition, field.Matchups.Count, field.Secondaries.Count));
        Assert.Equal(Library.Missing.Code, (await Book(json).MapAsync("long-1", Ct)).MustFail().Code);
    }

    [Fact]
    public async Task Without_files_there_is_nothing() =>
        Assert.Empty((await Book(new Shelf()).ForAsync(Army, Ct)).Secondaries);

    [Fact]
    public async Task Spanish_comes_from_its_own_file_or_else_in_English()
    {
        var spanish = await Helpers.In(Language.Spanish, () => Book(spanish: Spanish).ForAsync(Army, Ct));
        Assert.Equal(("Preparar y servir", "Tetera llena"), (spanish.Disposition, spanish.Matchups[0].Mission));
        var fallback = await Helpers.In(Language.Spanish, () => Book(spanish: "{ broken").ForAsync(Army, Ct));
        Assert.Equal("Full Pot", fallback.Matchups[0].Mission);
    }

    [Fact]
    public async Task Opens_a_map_by_its_name()
    {
        var shelf = new Shelf(("core-rules/battlefield.json", English), ("tables/brew/long-1.png", "picture"));
        Assert.Equal("picture"u8.ToArray(), (await Book(shelf).MapAsync("long-1", Ct)).Must());
    }

    [Theory]
    [InlineData("")]
    [InlineData("long-1.png")]
    [InlineData("tables/brew/long-1.png")]
    [InlineData("../core-rules/battlefield")]
    [InlineData("secret")]
    [InlineData("round-2")]
    public async Task Opens_nothing_else(string id)
    {
        var shelf = new Shelf(("core-rules/battlefield.json", English), ("tables/brew/long-1.png", "picture"), ("tables/brew/secret.png", "secret"));
        Assert.Equal(Library.Missing.Code, (await Book(shelf).MapAsync(id, Ct)).MustFail().Code);
        Assert.DoesNotContain(shelf.Opened, name => name.EndsWith(".png", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("Tea Guild (1 Detachment Points)\nBrew and Serve\nIncursion (1,000 Points)", "Brew and Serve")]
    [InlineData("Tea Guild (1 Detachment Points)\n\n  Brew and Serve \n", "Brew and Serve")]
    [InlineData("Tea Guild (1 Detachment Points)\nIncursion (1,000 Points)", null)]
    [InlineData("Tea Guild (1 Detachment Points)\nCHARACTERS", null)]
    [InlineData("Brew and Serve", null)]
    public void The_list_names_its_plan_right_below_the_detachments(string lines, string? plan) =>
        Assert.Equal(plan, ArmyListReader.ReadList($"Mine (50 Points)\n{lines}\n\nBrewer (50 Points)\n• 1x Ladle")?.Disposition);
}
