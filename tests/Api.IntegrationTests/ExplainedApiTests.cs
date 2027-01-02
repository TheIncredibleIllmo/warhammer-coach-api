using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Xunit;

namespace Api.IntegrationTests;

/// <summary>The explanations that arrive on the unit page, using only invented units.</summary>
public sealed class ExplainedApiTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    private const string Units = "/api/army/units";
    private const string Walker = Units + "/iron-walker";
    private const string Sheet = """
        DATASHEET: CLOCKWORK SCOUT

        ## STATS
        M 6" | T 4 | SV 3+ | W 2 | LD 6+ | OC 1

        ## ABILITIES
        Spring Signal: The scout rings a bell to guide its crew.

        ## RANGED WEAPONS
        - Gear Launcher [TWIN-LINKED]: Range 18" | A 2 | BS 3+ | S 4 | AP 0 | D 1
        - Cog Thrower [TWIN-LINKED]: Range 12" | A 1 | BS 4+ | S 4 | AP 0 | D 1
        - Spare Blaster [RAPID FIRE 1]: Range 12" | A 1 | BS 4+ | S 4 | AP 0 | D 1

        ## KEYWORDS
        INFANTRY
        """;
    private const string List = """
        Bell Brigade (50 Points)

        Clockwork Scout (50 Points)
          • 1x Gear Launcher
          • 1x Cog Thrower
        """;

    private readonly HttpClient _client = api.CreateClient();
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task The_practice_walker_lists_its_own_abilities_and_each_weapon_has_its_own()
    {
        var unit = await _client.GetFromJsonAsync<JsonElement>(Walker, Ct);
        Assert.Equal("Iron Walker", unit.GetProperty("name").GetString());
        Assert.Collection(unit.GetProperty("explained").EnumerateArray(),
            repair => AssertAbility(repair, "Practice Repair", null),
            demise => AssertAbility(demise, "Deadly Demise 1", "24.08"));
        Assert.Collection(OnWeapon(unit, "Twin Cannon"),
            linked => AssertAbility(linked, "TWIN-LINKED", "24.38"),
            sustained => AssertAbility(sustained, "SUSTAINED HITS 1", "24.36"));
        Assert.Collection(OnWeapon(unit, "Fire Spout"), torrent => AssertAbility(torrent, "TORRENT", "24.37"));
    }

    [Theory]
    [InlineData("en-US")]
    [InlineData("es-419")]
    public async Task The_walker_explains_the_same_wound_roll_in_the_requested_language(string language)
    {
        var (repairText, means, exampleText, miss, wound) = language == "es-419"
            ? ("Una vez por partida, repara una herida.", "Puedes volver a tirar una tirada para herir fallada.",
                "Contra un enemigo con resistencia 6 (T6), un 3 falla al tirar para herir con Twin Cannon. Si vuelves a tirar y sacas un 4, hieres.", "No hiere", "Herida normal")
            : ("Once per battle, repair one wound.", "You may roll a failed wound roll again.",
                "Against an enemy with toughness 6 (T6), a 3 on the wound roll with Twin Cannon fails. If you roll again and get a 4, you wound.", "No wound", "Normal wound");
        using var request = new HttpRequestMessage(HttpMethod.Get, Walker);
        request.Headers.Add("Accept-Language", language);
        using var response = await _client.SendAsync(request, Ct);
        response.EnsureSuccessStatusCode();
        var unit = await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
        var explained = unit.GetProperty("explained").EnumerateArray();

        var repair = explained.Single(ability => ability.GetProperty("name").GetString() == "Practice Repair");
        Assert.Equal(repairText, repair.GetProperty("text").GetString());
        var linked = OnWeapon(unit, "Twin Cannon").Single(ability => ability.GetProperty("name").GetString() == "TWIN-LINKED");
        Assert.Equal(means, linked.GetProperty("means").GetString());
        var example = linked.GetProperty("example");
        Assert.Equal(exampleText, example.GetProperty("text").GetString());
        Assert.Equal([(3, false, miss), (4, true, wound)], example.GetProperty("dice").EnumerateArray()
            .Select(die => (die.GetProperty("value").GetInt32(), die.GetProperty("works").GetBoolean(), die.GetProperty("note").GetString())));
        Assert.Equal(JsonValueKind.Null, example.GetProperty("sums").ValueKind);
        Assert.Equal(JsonValueKind.Null, example.GetProperty("distance").ValueKind);
    }

    [Fact]
    public async Task Each_walker_example_has_only_the_picture_that_applies()
    {
        var unit = await _client.GetFromJsonAsync<JsonElement>(Walker, Ct);
        Assert.Collection(unit.GetProperty("explained").EnumerateArray(),
            repair => Assert.Equal(JsonValueKind.Null, repair.GetProperty("example").ValueKind),
            demise => AssertPicture(demise, "dice"));
        Assert.All(OnWeapon(unit, "Twin Cannon"), ability => AssertPicture(ability, "dice"));
        Assert.All(OnWeapon(unit, "Fire Spout"), ability => AssertPicture(ability, "sums"));
    }

    [Fact]
    public async Task A_shared_weapon_ability_stands_with_each_weapon_and_uses_its_name()
    {
        var unit = await GetScoutAsync("{}");
        Assert.Collection(unit.GetProperty("explained").EnumerateArray(), signal => AssertAbility(signal, "Spring Signal", null));
        foreach (var weapon in new[] { "Gear Launcher", "Cog Thrower" })
            Assert.Contains(weapon, OnWeapon(unit, weapon).Single().GetProperty("example").GetProperty("text").GetString());
    }

    [Fact]
    public async Task A_word_of_the_army_comes_with_its_choices()
    {
        var unit = await GetScoutAsync("""
            {
              "abilities": { "Spring Signal": "The scout picks a bell tune." },
              "words": [{ "name": "Bell tunes", "means": "A tune for the crew.", "forms": ["bell tune"],
                          "choices": [{ "name": "Fast", "means": "Walk farther" }, { "name": "Slow", "means": "Aim better" }] }]
            }
            """);
        var word = unit.GetProperty("explained")[0].GetProperty("words").EnumerateArray().Single();

        Assert.Equal("Bell tunes", word.GetProperty("name").GetString());
        Assert.Equal(["Fast", "Slow"], word.GetProperty("choices").EnumerateArray().Select(choice => choice.GetProperty("name").GetString()));
    }

    [Theory]
    [InlineData("Spring Signal")]
    [InlineData("sPRING sIGNAL")]
    public async Task The_datasheet_ability_shows_its_notes_example_regardless_of_case(string key)
    {
        var unit = await GetScoutAsync($$"""
            {
              "examples": {
                "{{key}}": {
                  "text": "The crew hears the bell up to 6 inches away.",
                  "distance": { "mark": 6, "end": 12, "near": "Heard", "far": "Silent" }
                }
              }
            }
            """);
        Assert.Equal("Clockwork Scout", unit.GetProperty("name").GetString());
        var signal = unit.GetProperty("explained").EnumerateArray()
            .Single(ability => ability.GetProperty("name").GetString() == "Spring Signal");
        Assert.Equal("The scout rings a bell to guide its crew.", signal.GetProperty("text").GetString());
        var example = signal.GetProperty("example");
        Assert.Equal("The crew hears the bell up to 6 inches away.", example.GetProperty("text").GetString());
        var distance = example.GetProperty("distance");
        Assert.Equal((6d, 12d, "Heard", "Silent"), (distance.GetProperty("mark").GetDouble(),
            distance.GetProperty("end").GetDouble(), distance.GetProperty("near").GetString(), distance.GetProperty("far").GetString()));
        Assert.Equal(JsonValueKind.Null, example.GetProperty("dice").ValueKind);
        Assert.Equal(JsonValueKind.Null, example.GetProperty("sums").ValueKind);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{ broken")]
    public async Task Broken_notes_leave_the_datasheet_ability_on_the_page_without_an_example(string notes)
    {
        var unit = await GetScoutAsync(notes);
        Assert.Equal("Clockwork Scout", unit.GetProperty("name").GetString());
        var signal = unit.GetProperty("explained").EnumerateArray()
            .Single(ability => ability.GetProperty("name").GetString() == "Spring Signal");
        Assert.Equal("The scout rings a bell to guide its crew.", signal.GetProperty("text").GetString());
        Assert.Equal(JsonValueKind.Null, signal.GetProperty("example").ValueKind);
    }

    [Fact]
    public async Task A_unit_without_abilities_has_an_empty_explained_list()
    {
        var unit = await _client.GetFromJsonAsync<JsonElement>(Units + "/champion", Ct);
        Assert.Empty(unit.GetProperty("explained").EnumerateArray());
    }

    [Fact]
    public async Task A_unit_that_does_not_exist_returns_not_found()
    {
        using var response = await _client.GetAsync(Units + "/missing-clockwork-scout", Ct);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private async Task<JsonElement> GetScoutAsync(string notes)
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            var faction = root.CreateSubdirectory("bell-brigade");
            var lists = faction.CreateSubdirectory("army-lists");
            var sheets = faction.CreateSubdirectory("datasheets");
            File.WriteAllText(Path.Combine(lists.FullName, "list.txt"), List);
            File.WriteAllText(Path.Combine(sheets.FullName, "scout.txt"), Sheet);
            File.WriteAllText(Path.Combine(faction.FullName, "army-notes.json"), notes);

            await using var host = api.WithWebHostBuilder(builder => builder.UseSetting("Library:Folder", root.FullName));
            using var client = host.CreateClient();
            return await client.GetFromJsonAsync<JsonElement>(Units + "/clockwork-scout", Ct);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    private static IEnumerable<JsonElement> OnWeapon(JsonElement unit, string name) =>
        unit.GetProperty("weapons").EnumerateArray().Single(weapon => weapon.GetProperty("name").GetString() == name)
            .GetProperty("keywords").EnumerateArray();

    private static void AssertAbility(JsonElement ability, string name, string? rule)
    {
        Assert.Equal(name, ability.GetProperty("name").GetString());
        Assert.Equal(rule, ability.GetProperty("rule").GetString());
    }

    private static void AssertPicture(JsonElement ability, string picture)
    {
        var example = ability.GetProperty("example");
        Assert.Equal(picture == "dice" ? JsonValueKind.Array : JsonValueKind.Null, example.GetProperty("dice").ValueKind);
        Assert.Equal(picture == "sums" ? JsonValueKind.Array : JsonValueKind.Null, example.GetProperty("sums").ValueKind);
        Assert.Equal(JsonValueKind.Null, example.GetProperty("distance").ValueKind);
    }
}
