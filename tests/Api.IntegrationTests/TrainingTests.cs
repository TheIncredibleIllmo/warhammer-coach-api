using System.Net;
using System.Net.Http.Json;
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
    public async Task Overlapping_answers_and_duels_lose_no_points()
    {
        var before = await GetProgressAsync();

        var duels = Enumerable.Range(0, 10).Select(_ => RollAsync(Duel.All.Keys[0]));
        var answers = Enumerable.Range(0, 10).Select(async _ => (await AnswerAsync("hit-3-open", "3+")).XpEarned);
        var earned = await Task.WhenAll(duels.Concat(answers));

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
    public async Task Rolling_a_duel_returns_three_steps_and_earns_points()
    {
        var duel = await _client.GetFromJsonAsync<GetDuel.Response>("/api/training/duel", Ct);
        var before = await GetProgressAsync();

        var response = await _client.PostAsJsonAsync("/api/training/duel/rolls", new RollDuel.Request(duel!.Key, 2), Ct);
        var roll = (await response.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<RollDuel.Response>(Ct))!;
        var after = await GetProgressAsync();

        Assert.Equal(["Hit", "Wound", "Save"], roll.Steps.Select(s => s.Name));
        Assert.True(after.Xp > before.Xp);
        Assert.Equal(before.Xp + roll.XpEarned, after.Xp);
    }

    [Fact]
    public async Task The_next_duel_is_never_the_one_just_played()
    {
        var played = Duel.All.Keys[0];

        for (var i = 0; i < 50; i++)
        {
            var next = await _client.GetFromJsonAsync<GetDuel.Response>($"/api/training/duel?after={played}", Ct);
            Assert.NotEqual(played, next!.Key);
        }
    }

    [Fact]
    public async Task An_unknown_duel_is_not_found()
    {
        var response = await _client.PostAsJsonAsync("/api/training/duel/rolls", new RollDuel.Request("nope", 1), Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private async Task<AnswerCard.Response> AnswerAsync(string card, string choice)
    {
        var response = await _client.PostAsJsonAsync("/api/training/answers", new AnswerCard.Request(card, choice), Ct);
        return (await response.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<AnswerCard.Response>(Ct))!;
    }

    private async Task<int> RollAsync(string duel)
    {
        var response = await _client.PostAsJsonAsync("/api/training/duel/rolls", new RollDuel.Request(duel, 2), Ct);
        return (await response.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<RollDuel.Response>(Ct))!.XpEarned;
    }

    private async Task<GetProgress.Response> GetProgressAsync() =>
        (await _client.GetFromJsonAsync<GetProgress.Response>("/api/training/progress", Ct))!;
}
