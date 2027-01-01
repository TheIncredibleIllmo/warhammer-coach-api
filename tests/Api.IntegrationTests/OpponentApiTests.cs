using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace Api.IntegrationTests;

/// <summary>The enemy pages and the enemy of "Play one turn" through the real API. Without a library, the practice army is the only one.</summary>
public sealed class OpponentApiTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    private readonly HttpClient _client = api.CreateClient();
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Without_a_library_the_practice_army_is_the_only_enemy()
    {
        var list = await _client.GetFromJsonAsync<JsonElement>("/api/opponents", Ct);

        Assert.Equal(1, list.GetArrayLength());
        Assert.False(list[0].GetProperty("isReal").GetBoolean());
    }

    [Fact]
    public async Task The_army_opens_under_the_id_the_list_gave_it()
    {
        var list = await _client.GetFromJsonAsync<JsonElement>("/api/opponents", Ct);
        var id = list[0].GetProperty("id").GetString();

        var response = await _client.GetAsync($"/api/opponents/{id}", Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task An_unknown_army_is_not_found()
    {
        var response = await _client.GetAsync("/api/opponents/nobody-knows-this", Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task The_enemy_of_play_one_turn_is_named_as_the_list_names_it()
    {
        var list = await _client.GetFromJsonAsync<JsonElement>("/api/opponents", Ct);
        var listed = list[0].GetProperty("units").EnumerateArray().Select(u => u.GetProperty("id").GetString()).ToHashSet();

        var lesson = await _client.GetFromJsonAsync<JsonElement>("/api/lessons/play-turn", Ct);
        var enemy = lesson.GetProperty("cast")[2].GetProperty("id").GetString();

        Assert.Contains(enemy, listed);
    }
}
