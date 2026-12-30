using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Features.Players;

public static class GetPlayer
{
    public sealed record Response(string Callsign, string Faction, int CardsPerSession);

    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/player", Handle).WithName("getPlayer").WithTags("Player");

    private static async Task<Ok<Response>> Handle(IPlayerRepository players, CancellationToken ct) =>
        TypedResults.Ok(await players.GetAsync(ct));
}
