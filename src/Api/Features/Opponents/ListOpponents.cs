using Api.Common;
using Api.Features.Armies;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Features.Opponents;

/// <summary>The armies the player can learn to face.</summary>
public static class ListOpponents
{
    /// <param name="Plays">How this army plays, in one or two sentences.</param>
    public sealed record OpponentSummary(string Id, string Name, string Plays)
    {
        /// <summary>False for the invented practice opponent.</summary>
        public required bool IsReal { get; init; }

        /// <summary>Sorted as in its list. A lesson about attacks takes the id as its target.</summary>
        public required IReadOnlyList<OpponentUnit> Units { get; init; }
    }

    public sealed record OpponentUnit(string Id, string Name, string Kind, int Models);

    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/opponents", Handle).WithName("listOpponents").WithTags("Opponents");

    private static async Task<Results<Ok<IReadOnlyList<OpponentSummary>>, ProblemHttpResult>> Handle(ArmySource source, CancellationToken ct) =>
        Result.Ok<IReadOnlyList<OpponentSummary>>([.. (await source.LoadOpponentsAsync(ct)).Select(Describe)]).ToHttp();

    private static OpponentSummary Describe(Opponent opponent) => new(opponent.Id, opponent.Name, opponent.Plays)
    {
        IsReal = opponent.IsReal,
        Units = [.. opponent.Units.Select(u => new OpponentUnit(opponent.TargetId(u), u.Name, u.Kind, u.Models))],
    };
}
