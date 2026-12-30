using System.Net;
using System.Net.Http.Json;
using Api.Data;
using Api.Features.Players;
using Api.Features.Training;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Api.IntegrationTests;

/// <summary>An expected problem ends in an answer, not in an exception. This class has a database of its own.</summary>
public sealed class MissingPlayerTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Without_a_player_every_page_that_needs_one_says_not_found()
    {
        var client = api.CreateClient();
        await using (var scope = api.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<AppDbContext>().Players.ExecuteDeleteAsync(Ct);
        }

        HttpResponseMessage[] answers =
        [
            await client.GetAsync("/api/player", Ct),
            await client.GetAsync("/api/lessons", Ct),
            await client.GetAsync("/api/training/progress", Ct),
            await client.PutAsJsonAsync("/api/player", new SavePlayer.Request("Ana", "custodes", 10), Ct),
            await client.PostAsJsonAsync("/api/training/answers", new AnswerCard.Request("wound-4-4", "4+"), Ct),
            await client.PostAsync("/api/lessons/turn/finish", null, Ct),
            await client.DeleteAsync("/api/lessons/turn/place", Ct),
        ];

        Assert.All(answers, answer => Assert.Equal(HttpStatusCode.NotFound, answer.StatusCode));
    }
}
