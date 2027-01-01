using System.Net;
using System.Net.Http.Json;
using Api.Features.Armies;
using Xunit;

namespace Api.IntegrationTests;

/// <summary>Pasting a list. The tests run without a rules folder, so no unit has a datasheet here.</summary>
public sealed class ArmyListApiTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    private const string Text = "Tea time (190 Points)\n\nIncursion (1,000 Points)\n\nTest Boss (110 Points)\n  • 1x Test Gun\n\nTest Squad (80 Points)\n  • 5x Test Gun\n";
    private readonly HttpClient _client = api.CreateClient();
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_pasted_list_stays_until_it_is_forgotten()
    {
        var saved = await _client.PutAsJsonAsync("/api/army/list", new { text = Text }, Ct);
        saved.EnsureSuccessStatusCode();
        var answer = await saved.Content.ReadFromJsonAsync<GetArmyList.Response>(Ct);
        var later = await GetAsync();

        Assert.Equal(("Tea time", GetArmyList.ListSource.Saved, false, 190, 1000), (later.Name, later.Source, later.InUse, later.Points, later.Limit));
        Assert.Equal([new("Test Boss", 110, null), new("Test Squad", 80, null)], later.Units);
        Assert.Equivalent(later, answer, strict: true);

        // Nothing here has a datasheet, so the lessons go on with the practice army.
        Assert.False((await _client.GetFromJsonAsync<GetArmy.Response>("/api/army", Ct))!.IsYours);

        // Nor is there any swap to work out, but the page still gets its answer.
        Assert.Empty((await _client.GetFromJsonAsync<GetSwaps.Response>("/api/army/swaps", Ct))!.Swaps);

        Assert.Equal(HttpStatusCode.NoContent, (await _client.DeleteAsync("/api/army/list", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await _client.DeleteAsync("/api/army/list", Ct)).StatusCode);
        var practice = await GetAsync();
        Assert.Equal((GetArmyList.ListSource.Practice, true, null), (practice.Source, practice.InUse, practice.Points));
        Assert.All(practice.Units, u => Assert.NotNull(u.Id));
        Assert.NotEmpty(practice.Units);
    }

    [Fact]
    public async Task A_text_that_is_no_list_changes_nothing()
    {
        var before = await GetAsync();
        foreach (var text in new[] { "", "Dear diary", new string('x', SaveArmyList.Longest + 1) })
            Assert.Equal(HttpStatusCode.BadRequest, (await _client.PutAsJsonAsync("/api/army/list", new { text }, Ct)).StatusCode);

        Assert.Equivalent(before, await GetAsync(), strict: true);
    }

    private async Task<GetArmyList.Response> GetAsync() =>
        (await _client.GetFromJsonAsync<GetArmyList.Response>("/api/army/list", Ct))!;
}
