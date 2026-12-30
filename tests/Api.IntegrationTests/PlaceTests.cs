using System.Net;
using System.Net.Http.Json;
using Api.Data;
using Api.Features.Lessons;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Api.IntegrationTests;

/// <summary>Leaving a lesson in the middle and coming back.</summary>
public sealed class PlaceTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    private const string Walker = "unit=iron-walker&weapon=Twin%20Cannon&target=shield-squad";
    private readonly HttpClient _client = api.CreateClient();
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task The_player_goes_on_where_they_stopped_with_the_same_dice()
    {
        await _client.DeleteAsync("/api/lessons/shoot/place", Ct); // another test may have left one, for other units
        var before = await GetAsync("shoot");
        var place = Until(before, 4);
        Assert.Equal(HttpStatusCode.NoContent, await SaveAsync("shoot", place));

        var after = await GetAsync("shoot");
        var spanish = await GetAsync("shoot", language: "es-419");

        Assert.Equivalent(place, after.Place, strict: true);
        Assert.Equal(Dice(before), Dice(after));
        Assert.Equal(Dice(before), Dice(spanish));
        Assert.Equal(4, spanish.Place.Step);
    }

    [Fact]
    public async Task The_list_says_how_far_the_player_is()
    {
        Assert.Null((await SummaryAsync("move")).Halfway);

        var lesson = await GetAsync("move");
        await SaveAsync("move", Until(lesson, 2));

        Assert.Equal(new ListLessons.Halfway(3, lesson.Steps.Count), (await SummaryAsync("move")).Halfway);
    }

    [Fact]
    public async Task A_lesson_about_attacks_goes_on_with_the_units_the_player_chose()
    {
        var lesson = await GetAsync($"fight?unit=iron-walker&target=line-squad");
        await SaveAsync("fight?unit=iron-walker&target=line-squad", Until(lesson, 2));

        var same = await GetAsync("fight");
        var other = await GetAsync("fight?unit=line-squad&target=iron-walker");

        Assert.Equal((lesson.Choice, 2), (same.Choice, same.Place.Step));
        Assert.Equal(("line-squad", 0), (other.Choice!.Unit, other.Place.Step));
    }

    [Theory]
    [InlineData("""{ "seed": 1, "step": 0, "picks": null, "rolled": [] }""")]
    [InlineData("""{ "seed": 1, "step": 0, "picks": [], "rolled": null }""")]
    public async Task A_body_with_null_where_a_list_belongs_is_invalid(string body)
    {
        using var content = new StringContent(body, System.Text.Encoding.UTF8, "application/json");

        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PutAsync("/api/lessons/turn/place", content, Ct)).StatusCode);
    }

    [Fact]
    public async Task Finishing_or_starting_again_forgets_the_place()
    {
        var lesson = await GetAsync("turn");
        await SaveAsync("turn", Until(lesson, 1));
        (await _client.PostAsync("/api/lessons/turn/finish", null, Ct)).EnsureSuccessStatusCode();
        Assert.Equal(0, (await GetAsync("turn")).Place.Step);

        await SaveAsync("turn", Until(lesson, 1));
        Assert.Equal(HttpStatusCode.NoContent, (await _client.DeleteAsync("/api/lessons/turn/place", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await _client.DeleteAsync("/api/lessons/turn/place", Ct)).StatusCode);
        Assert.Equal(0, (await GetAsync("turn")).Place.Step);
        Assert.Null((await SummaryAsync("turn")).Halfway);
    }

    [Fact]
    public async Task A_place_that_makes_no_sense_is_refused()
    {
        var lesson = await GetAsync("command");

        Assert.Equal(HttpStatusCode.BadRequest, await SaveAsync("command", Until(lesson, 1) with { Step = 99 }));
        Assert.Equal(HttpStatusCode.NotFound, await SaveAsync("nope", lesson.Place));
        Assert.Equal(HttpStatusCode.NotFound, await SaveAsync("shoot?unit=nobody", lesson.Place));
        Assert.Equal(0, (await GetAsync("command")).Place.Step);
    }

    [Fact]
    public async Task Saving_twice_at_once_keeps_one_place()
    {
        var lesson = await GetAsync($"shoot?{Walker}");

        var answers = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => SaveAsync($"shoot?{Walker}", Until(lesson, 1))));

        Assert.All(answers, answer => Assert.Equal(HttpStatusCode.NoContent, answer));
    }

    [Fact]
    public async Task A_place_of_a_lesson_that_got_longer_starts_again()
    {
        var lesson = await GetAsync("stratagems");
        Assert.Equal(HttpStatusCode.NoContent, await SaveAsync("stratagems", Until(lesson, 1)));
        Assert.Equal(1, (await GetAsync("stratagems")).Place.Step);

        await using var scope = api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.LessonPlaces.Where(p => p.LessonId == "stratagems").ExecuteUpdateAsync(p => p.SetProperty(x => x.Steps, x => x.Steps - 1), Ct);

        Assert.Equal(0, (await GetAsync("stratagems")).Place.Step);
        var lessons = await _client.GetFromJsonAsync<List<ListLessons.LessonSummary>>("/api/lessons", Ct);
        Assert.Null(lessons!.Single(l => l.Id == "stratagems").Halfway); // the list says the same as the lesson
    }

    [Fact]
    public async Task Saving_and_forgetting_at_once_never_fails()
    {
        var lesson = await GetAsync("objective");

        var answers = await Task.WhenAll(Enumerable.Range(0, 24).Select(async i => i % 2 == 0
            ? await SaveAsync("objective", Until(lesson, 1))
            : (await _client.DeleteAsync("/api/lessons/objective/place", Ct)).StatusCode));

        Assert.All(answers, answer => Assert.Equal(HttpStatusCode.NoContent, answer));
    }

    /// <summary>The place of a player who answered and rolled everything before this step.</summary>
    private static Place Until(GetLesson.Response lesson, int step)
    {
        var before = lesson.Steps.Take(step).ToList();
        return new(lesson.Place.Seed, step, [.. before.Select(s => s.Ask is null ? -1 : 0)])
        {
            Rolled = [.. before.Index().Where(s => s.Item.Roll is not null).Select(s => s.Index)],
        };
    }

    private static IEnumerable<int> Dice(GetLesson.Response lesson) => lesson.Steps.SelectMany(s => s.Roll?.Dice ?? []);

    private async Task<HttpStatusCode> SaveAsync(string path, Place place)
    {
        var parts = path.Split('?');
        return (await _client.PutAsJsonAsync($"/api/lessons/{parts[0]}/place?{parts.ElementAtOrDefault(1)}", place, Ct)).StatusCode;
    }

    private async Task<GetLesson.Response> GetAsync(string path, string language = "en-US")
    {
        var request = new HttpRequestMessage(HttpMethod.Get, $"/api/lessons/{path}");
        request.Headers.Add("Accept-Language", language);
        return (await (await _client.SendAsync(request, Ct)).EnsureSuccessStatusCode().Content.ReadFromJsonAsync<GetLesson.Response>(Ct))!;
    }

    private async Task<ListLessons.LessonSummary> SummaryAsync(string id) =>
        (await _client.GetFromJsonAsync<List<ListLessons.LessonSummary>>("/api/lessons", Ct))!.Single(l => l.Id == id);
}
