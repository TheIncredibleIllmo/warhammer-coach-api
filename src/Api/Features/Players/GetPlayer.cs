using Api.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Features.Players;

public static class GetPlayer
{
    public sealed record Response(string Callsign, string Faction, int CardsPerSession);

    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/player", Handle).ProducesProblem(404).WithName("getPlayer").WithTags("Player");

    private static async Task<Results<Ok<Response>, ProblemHttpResult>> Handle(IPlayerRepository players, CancellationToken ct) =>
        (await players.GetAsync(ct)).ToHttp();
}
