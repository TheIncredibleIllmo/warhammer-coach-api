using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Xunit;

namespace Api.IntegrationTests;

/// <summary>The codex and battlefield pages through the real API, using only an invented library.</summary>
public sealed class LibraryPagesApiTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    private const string List = """
        Lantern Guard (100 Points)

        Incursion (1,000 Points)

        Brass Wick (1 Detachment Points)
        Light the Way

        Oil Carrier (50 Points)
          • 1x Spark Launcher

        Wick Trimmer (50 Points)
          • 1x Brass Shears
        """;

    /// <summary>Too little for the lessons, which then use the practice army.</summary>
    private const string SmallList = """
        Lantern Guard (50 Points)

        Brass Wick (1 Detachment Points)
        Light the Way

        Oil Carrier (50 Points)
          • 1x Spark Launcher
        """;

    private const string CarrierSheet = """
        DATASHEET: OIL CARRIER

        ## STATS
        M 6" | T 4 | SV 3+ | W 2 | LD 6+ | OC 1

        ## RANGED WEAPONS
        - Spark Launcher: Range 18" | A 2 | BS 3+ | S 4 | AP 0 | D 1
        - Flare Lantern: Range 24" | A 4 | BS 3+ | S 6 | AP -1 | D 2

        ## WARGEAR OPTIONS
        • This model can be equipped with 1 Flare Lantern.

        ## KEYWORDS
        INFANTRY
        """;

    private const string TrimmerSheet = """
        DATASHEET: WICK TRIMMER

        ## STATS
        M 5" | T 4 | SV 3+ | W 2 | LD 6+ | OC 1

        ## MELEE WEAPONS
        - Brass Shears: Range Melee | A 2 | WS 3+ | S 4 | AP 0 | D 1

        ## KEYWORDS
        INFANTRY
        """;

    private const string Codex = """
        # LANTERN CODEX
        Source: nobody's book.

        ## GLASS SHADE   [PAGE_1]

        Detachment rule, CLEAR GLASS: Friendly GLASS units shine.

        Enhancements
        - Polished Lens: GLASS model only. Shines bright.

        Stratagems
        BRIGHT FLASH, 1CP
        When: Your Shooting phase.
        Target: One friendly GLASS unit.
        Effect: It flashes.


        ## BRASS WICK   [PAGE_2]

        Detachment rule, STEADY FLAME: Friendly WICK units burn.

        Enhancements
        - Copper Cap: WICK model only. Keeps the wind out.

        Stratagems
        HOT OIL, 1CP
        When: Your Shooting phase.
        Target: One friendly WICK unit.
        Effect: It burns.
        """;

    private const string Points = """
        # POINTS

        ## Enhancements, Brass Wick
        Copper Cap: 15

        ## Oil Carrier weapon options
        Flare Lantern: 10
        """;

    private const string Battlefield = """
        {
          "names": { "Light the Way": "Light the Way" },
          "matchups": [
            {
              "yours": "Light the Way",
              "opponent": "Blow Out the Candle",
              "mission": "Keep the Flame",
              "scoring": [{ "when": "End of your turn", "what": "You hold the lantern.", "points": "3" }],
              "tables": [
                { "deployment": "Long Bench", "map": "tables/lantern/long-bench.png", "home": [10, 14] }
              ]
            }
          ],
          "secondaries": []
        }
        """;

    private static readonly byte[] MapBytes = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x01, 0x02];

    private readonly HttpClient _client = api.CreateClient();
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task The_codex_puts_the_lists_detachment_first_with_its_enhancement_points()
    {
        var codex = await WithLibraryAsync(client => client.GetFromJsonAsync<JsonElement>("/api/codex", Ct));

        var detachments = codex.GetProperty("detachments").EnumerateArray().ToArray();
        Assert.Equal(2, detachments.Length);

        var brass = detachments[0];
        Assert.Equal("Brass Wick", brass.GetProperty("name").GetString());
        Assert.True(brass.GetProperty("yours").GetBoolean());
        var copperCap = Assert.Single(brass.GetProperty("enhancements").EnumerateArray());
        Assert.Equal("Copper Cap", copperCap.GetProperty("explained").GetProperty("name").GetString());
        Assert.Equal(15, copperCap.GetProperty("points").GetInt32());

        var glass = detachments[1];
        Assert.Equal("Glass Shade", glass.GetProperty("name").GetString());
        Assert.False(glass.GetProperty("yours").GetBoolean());
        var lens = Assert.Single(glass.GetProperty("enhancements").EnumerateArray());
        Assert.Equal("Polished Lens", lens.GetProperty("explained").GetProperty("name").GetString());
        Assert.Equal(JsonValueKind.Null, lens.GetProperty("points").ValueKind);
    }

    [Fact]
    public async Task The_battlefield_shows_the_plan_the_mission_and_the_table_distance()
    {
        var battlefield = await WithLibraryAsync(client => client.GetFromJsonAsync<JsonElement>("/api/battlefield", Ct));

        Assert.Equal("Light the Way", battlefield.GetProperty("disposition").GetString());
        var matchup = Assert.Single(battlefield.GetProperty("matchups").EnumerateArray());
        Assert.Equal("Blow Out the Candle", matchup.GetProperty("opponent").GetString());
        Assert.Equal("Keep the Flame", matchup.GetProperty("mission").GetString());

        var table = Assert.Single(matchup.GetProperty("tables").EnumerateArray());
        Assert.Equal("Long Bench", table.GetProperty("deployment").GetString());
        Assert.Equal("long-bench", table.GetProperty("map").GetString());
        Assert.Equal(20d, table.GetProperty("homeDistance").GetDouble());
    }

    [Fact]
    public async Task A_list_too_small_for_the_lessons_still_gets_its_codex_and_battlefield()
    {
        var (codex, battlefield) = await WithLibraryAsync(
            async client => (await client.GetFromJsonAsync<JsonElement>("/api/codex", Ct), await client.GetFromJsonAsync<JsonElement>("/api/battlefield", Ct)),
            SmallList);

        Assert.Equal("Brass Wick", codex.GetProperty("detachments")[0].GetProperty("name").GetString());
        Assert.True(codex.GetProperty("detachments")[0].GetProperty("yours").GetBoolean());
        Assert.Equal("Light the Way", battlefield.GetProperty("disposition").GetString());
        var table = Assert.Single(Assert.Single(battlefield.GetProperty("matchups").EnumerateArray()).GetProperty("tables").EnumerateArray());
        Assert.Equal("Oil Carrier", Assert.Single(table.GetProperty("reach").EnumerateArray()).GetProperty("unit").GetString());
    }

    [Fact]
    public async Task The_battlefield_map_returns_the_png_bytes()
    {
        var (status, mediaType, body) = await WithLibraryAsync(async client =>
        {
            using var response = await client.GetAsync("/api/battlefield/maps/long-bench", Ct);
            return (response.StatusCode, response.Content.Headers.ContentType?.MediaType, await response.Content.ReadAsByteArrayAsync(Ct));
        });

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal("image/png", mediaType);
        Assert.Equal(MapBytes, body);
    }

    [Theory]
    [InlineData("missing-map")]
    [InlineData("..%2Fbattlefield")]
    [InlineData("long-bench.png")]
    public async Task An_unknown_or_invalid_battlefield_map_returns_not_found(string id)
    {
        var status = await WithLibraryAsync(async client =>
        {
            using var response = await client.GetAsync($"/api/battlefield/maps/{id}", Ct);
            return response.StatusCode;
        });

        Assert.Equal(HttpStatusCode.NotFound, status);
    }

    [Fact]
    public async Task With_the_practice_army_codex_and_battlefield_return_empty_lists()
    {
        using var codexResponse = await _client.GetAsync("/api/codex", Ct);
        Assert.Equal(HttpStatusCode.OK, codexResponse.StatusCode);
        var codex = await codexResponse.Content.ReadFromJsonAsync<JsonElement>(Ct);
        Assert.Empty(codex.GetProperty("detachments").EnumerateArray());
        Assert.Empty(codex.GetProperty("armyRules").EnumerateArray());

        using var battlefieldResponse = await _client.GetAsync("/api/battlefield", Ct);
        Assert.Equal(HttpStatusCode.OK, battlefieldResponse.StatusCode);
        var battlefield = await battlefieldResponse.Content.ReadFromJsonAsync<JsonElement>(Ct);
        Assert.Equal(JsonValueKind.Null, battlefield.GetProperty("disposition").ValueKind);
        Assert.Empty(battlefield.GetProperty("matchups").EnumerateArray());
        Assert.Empty(battlefield.GetProperty("secondaries").EnumerateArray());
    }

    [Fact]
    public async Task A_datasheet_a_price_and_free_points_give_a_swap()
    {
        var swaps = await WithLibraryAsync(client => client.GetFromJsonAsync<JsonElement>("/api/army/swaps", Ct));

        Assert.Equal(900, swaps.GetProperty("spare").GetInt32());
        var swap = Assert.Single(swaps.GetProperty("swaps").EnumerateArray());
        Assert.Equal("Oil Carrier", swap.GetProperty("unit").GetString());
        Assert.Equal("Flare Lantern", swap.GetProperty("to").GetString());
        Assert.Equal(10, swap.GetProperty("points").GetInt32());
    }

    private async Task<T> WithLibraryAsync<T>(Func<HttpClient, Task<T>> action, string list = List)
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            var faction = root.CreateSubdirectory("lantern-makers");
            var lists = faction.CreateSubdirectory("army-lists");
            var sheets = faction.CreateSubdirectory("datasheets");
            File.WriteAllText(Path.Combine(lists.FullName, "list.txt"), list);
            File.WriteAllText(Path.Combine(sheets.FullName, "carrier.txt"), CarrierSheet);
            File.WriteAllText(Path.Combine(sheets.FullName, "trimmer.txt"), TrimmerSheet);
            File.WriteAllText(Path.Combine(faction.FullName, "5-codex-detachments.md"), Codex);
            File.WriteAllText(Path.Combine(faction.FullName, "5a-points.md"), Points);

            var coreRules = root.CreateSubdirectory("core-rules");
            File.WriteAllText(Path.Combine(coreRules.FullName, "battlefield.json"), Battlefield);

            var tableDir = root.CreateSubdirectory("tables").CreateSubdirectory("lantern");
            File.WriteAllBytes(Path.Combine(tableDir.FullName, "long-bench.png"), MapBytes);

            await using var host = api.WithWebHostBuilder(builder => builder.UseSetting("Library:Folder", root.FullName));
            using var client = host.CreateClient();
            return await action(client);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }
}
