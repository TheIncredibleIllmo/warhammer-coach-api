using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Api.Features.Lessons;
using Xunit;

namespace Api.IntegrationTests;

public sealed class AtMostTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    private readonly HttpClient _client = api.CreateClient();
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task The_lesson_and_its_saved_place_show_the_step_limit()
    {
        const string path = "/api/lessons/play-turn";
        var lesson = (await _client.GetFromJsonAsync<GetLesson.Response>(path, Ct))!;
        var place = lesson.Place with { Step = 1, Picks = [-1] };
        Assert.Equal(HttpStatusCode.NoContent, (await _client.PutAsJsonAsync($"{path}/place", place, Ct)).StatusCode);

        try
        {
            var resumed = await _client.GetFromJsonAsync<JsonElement>(path, Ct);
            Assert.Equal(13, resumed.GetProperty("atMost").GetInt32());

            var lessons = await _client.GetFromJsonAsync<JsonElement>("/api/lessons", Ct);
            var summary = lessons.EnumerateArray().Single(l => l.GetProperty("id").GetString() == "play-turn");
            var halfway = summary.GetProperty("halfway");
            Assert.Equal(2, halfway.GetProperty("step").GetInt32());
            Assert.Equal(lesson.Steps.Count, halfway.GetProperty("steps").GetInt32());
            Assert.Equal(13, halfway.GetProperty("atMost").GetInt32());

            var move = await _client.GetFromJsonAsync<JsonElement>("/api/lessons/move", Ct);
            Assert.Equal(JsonValueKind.Null, move.GetProperty("atMost").ValueKind);
        }
        finally
        {
            (await _client.DeleteAsync($"{path}/place", Ct)).EnsureSuccessStatusCode();
        }
    }
}
