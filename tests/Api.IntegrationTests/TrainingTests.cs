using System.Net;
using System.Net.Http.Json;
using Api.Features.Lessons;
using Api.Features.Players;
using Api.Features.Training;
using Xunit;

namespace Api.IntegrationTests;

public sealed class TrainingTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    private readonly HttpClient _client = api.CreateClient();
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_missed_card_comes_back_first_and_a_correct_one_earns_points()
    {
        var before = await GetProgressAsync();

        var hit = await AnswerAsync("wound-4-4", "4+");
        var miss = await AnswerAsync("wound-8-4", "6+");
        var session = await _client.GetFromJsonAsync<List<StartSession.Question>>("/api/training/session?skill=wound&size=5", Ct);
        var after = await GetProgressAsync();

        Assert.True(hit.Correct);
        Assert.Equal((false, "2+"), (miss.Correct, miss.Answer));
        Assert.Equal("wound-8-4", session![0].Key);
        Assert.Equal(5, session.Count);
        Assert.True(after.ArmyPoints > before.ArmyPoints);
        Assert.Equal(before.Xp + hit.XpEarned + miss.XpEarned, after.Xp);
    }

    [Fact]
    public async Task An_unknown_card_is_not_found()
    {
        var response = await _client.PostAsJsonAsync("/api/training/answers", new AnswerCard.Request("nope", "4+"), Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task An_answer_the_card_does_not_offer_changes_nothing()
    {
        var before = await GetProgressAsync();

        var response = await _client.PostAsJsonAsync("/api/training/answers", new AnswerCard.Request("wound-4-4", "7+"), Ct);
        var after = await GetProgressAsync();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal((before.Xp, before.Streak), (after.Xp, after.Streak));
    }

    [Fact]
    public async Task Overlapping_answers_and_lessons_lose_no_points()
    {
        var before = await GetProgressAsync();

        var lessons = Enumerable.Range(0, 10).Select(async _ => (await FinishAsync("turn")).XpEarned);
        var answers = Enumerable.Range(0, 10).Select(async _ => (await AnswerAsync("hit-3-open", "3+")).XpEarned);
        var earned = await Task.WhenAll(lessons.Concat(answers));

        Assert.Equal(before.Xp + earned.Sum(), (await GetProgressAsync()).Xp);
    }

    [Fact]
    public async Task Player_settings_are_saved_and_invalid_ones_rejected()
    {
        var saved = await _client.PutAsJsonAsync("/api/player", new SavePlayer.Request("Ana", "custodes", 15), Ct);
        var rejected = await _client.PutAsJsonAsync("/api/player", new SavePlayer.Request("", "custodes", 15), Ct);
        var player = await _client.GetFromJsonAsync<GetPlayer.Response>("/api/player", Ct);

        Assert.Equal(HttpStatusCode.NoContent, saved.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
        Assert.Equal(new GetPlayer.Response("Ana", "custodes", 15), player);
    }

    [Fact]
    public async Task Every_question_brings_help_and_the_lesson_behind_it()
    {
        var session = await _client.GetFromJsonAsync<List<StartSession.Question>>("/api/training/session?skill=charge&size=5", Ct);

        Assert.All(session!, q => Assert.Equal(("charge", true), (q.Lesson, q.Help.Length > 0)));
    }

    [Fact]
    public async Task A_finished_lesson_is_remembered_and_pays_most_the_first_time()
    {
        var before = await GetProgressAsync();

        var first = await FinishAsync("move");
        var again = await FinishAsync("move");
        var lessons = await _client.GetFromJsonAsync<List<ListLessons.LessonSummary>>("/api/lessons", Ct);

        Assert.True(first.FirstTime);
        Assert.False(again.FirstTime);
        Assert.True(first.XpEarned > again.XpEarned);
        Assert.Equal(before.Xp + first.XpEarned + again.XpEarned, (await GetProgressAsync()).Xp);
        Assert.True(lessons!.Single(l => l.Id == "move").Done);
        Assert.False(lessons!.Single(l => l.Id == "fight").Done);
    }

    [Theory]
    [InlineData("/api/lessons/nope", HttpStatusCode.NotFound)]
    [InlineData("/api/lessons/shoot?unit=nobody", HttpStatusCode.NotFound)]
    [InlineData("/api/lessons/shoot?unit=line-squad&weapon=Long%20Rifle&target=iron-walker", HttpStatusCode.OK)]
    [InlineData("/api/army", HttpStatusCode.OK)]
    [InlineData("/api/stratagems", HttpStatusCode.OK)]
    public async Task Pages_answer_and_unknown_names_are_not_found(string path, HttpStatusCode expected) =>
        Assert.Equal(expected, (await _client.GetAsync(path, Ct)).StatusCode);

    [Fact]
    public async Task An_unknown_lesson_cannot_be_finished() =>
        Assert.Equal(HttpStatusCode.NotFound, (await _client.PostAsync("/api/lessons/nope/finish", null, Ct)).StatusCode);

    private async Task<AnswerCard.Response> AnswerAsync(string card, string choice)
    {
        var response = await _client.PostAsJsonAsync("/api/training/answers", new AnswerCard.Request(card, choice), Ct);
        return (await response.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<AnswerCard.Response>(Ct))!;
    }

    private async Task<FinishLesson.Response> FinishAsync(string lesson)
    {
        var response = await _client.PostAsync($"/api/lessons/{lesson}/finish", null, Ct);
        return (await response.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<FinishLesson.Response>(Ct))!;
    }

    private async Task<GetProgress.Response> GetProgressAsync() =>
        (await _client.GetFromJsonAsync<GetProgress.Response>("/api/training/progress", Ct))!;
}
