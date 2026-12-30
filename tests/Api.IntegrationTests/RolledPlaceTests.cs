using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Api.Features.Lessons;
using Xunit;

namespace Api.IntegrationTests;

public sealed class RolledPlaceTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    private const string Choice = "unit=iron-walker&weapon=Fire%20Spout&target=line-squad";
    private readonly HttpClient _client = api.CreateClient();
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task The_player_resumes_the_same_rolled_attack_in_either_language()
    {
        var before = await GetWithDamageAsync();
        var place = new Place(before.Place.Seed, 3, [0, 0, -1]) { Rolled = [2] };

        try
        {
            Assert.Equal(HttpStatusCode.NoContent, (await _client.PutAsJsonAsync($"/api/lessons/shoot/place?{Choice}", place, Ct)).StatusCode);

            var after = await GetAsync("shoot");
            var spanish = await GetAsync("shoot", "es-419");

            Assert.Equal(new GetLesson.Choice(false, "iron-walker", "Fire Spout", "line-squad"), before.Choice);
            Assert.Equal(before.Choice, after.Choice);
            Assert.Equal(before.Choice, spanish.Choice);
            Assert.Equivalent(place, after.Place, strict: true);
            Assert.Equivalent(place, spanish.Place, strict: true);
            Assert.Equal("How many attacks?", before.Steps[2].Title);
            Assert.Equal("Count your dice", after.Steps[3].Title);
            Assert.Equal("¿Cuántos ataques?", spanish.Steps[2].Title);
            Assert.Equal("Cuenta tus dados", spanish.Steps[3].Title);
            Assert.Single(before.Steps[2].Roll!.Dice);
            Assert.Equivalent(Dice(before), Dice(after), strict: true);
            Assert.Equivalent(Dice(before), Dice(spanish), strict: true);
        }
        finally
        {
            (await _client.DeleteAsync("/api/lessons/shoot/place", Ct)).EnsureSuccessStatusCode();
        }
    }

    [Fact]
    public async Task Choosing_another_target_starts_the_lesson_again()
    {
        var lesson = await GetAsync($"shoot?{Choice}");
        var place = new Place(lesson.Place.Seed, 3, [0, 0, -1]) { Rolled = [2] };

        try
        {
            Assert.Equal(HttpStatusCode.NoContent, (await _client.PutAsJsonAsync($"/api/lessons/shoot/place?{Choice}", place, Ct)).StatusCode);

            var other = await GetAsync("shoot?unit=iron-walker&weapon=Fire%20Spout&target=shield-squad");

            Assert.Equal(new GetLesson.Choice(false, "iron-walker", "Fire Spout", "shield-squad"), other.Choice);
            Assert.Equal(0, other.Place.Step);
            Assert.Empty(other.Place.Picks);
            Assert.Empty(other.Place.Rolled);
            Assert.Equal("May this unit shoot?", other.Steps[0].Title);
        }
        finally
        {
            (await _client.DeleteAsync("/api/lessons/shoot/place", Ct)).EnsureSuccessStatusCode();
        }
    }

    [Fact]
    public async Task The_attacks_roll_has_no_target_in_the_json()
    {
        using var response = await _client.GetAsync($"/api/lessons/shoot?{Choice}", Ct);
        response.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Ct));
        var step = json.RootElement.GetProperty("steps")[2];

        Assert.Equal("How many attacks?", step.GetProperty("title").GetString());
        Assert.Equal(JsonValueKind.Null, step.GetProperty("roll").GetProperty("target").ValueKind);
    }

    /// <summary>The dice are new each time, and a lesson where every shot fails ends before the damage.</summary>
    private async Task<GetLesson.Response> GetWithDamageAsync()
    {
        for (var attempt = 0; attempt < 100; attempt++)
        {
            var lesson = await GetAsync($"shoot?{Choice}");
            if (lesson.Steps.Any(step => step.Title == "Take off the damage")) return lesson;
        }

        throw new InvalidOperationException("No lesson out of 100 reached the damage.");
    }

    private static object?[] Dice(GetLesson.Response lesson) =>
        [.. lesson.Steps.Select(step => step.Roll is null ? null : new { step.Roll.Dice, step.Roll.Again })];

    private async Task<GetLesson.Response> GetAsync(string path, string language = "en-US")
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/lessons/{path}");
        request.Headers.Add("Accept-Language", language);
        using var response = await _client.SendAsync(request, Ct);
        return (await response.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<GetLesson.Response>(Ct))!;
    }
}
