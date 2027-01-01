using Api.Common;
using Api.Features.Armies;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Features.Battlefield;

/// <summary>What the player meets against each kind of opponent: the mission, how it scores, and the tables.</summary>
public static class GetBattlefield
{
    /// <param name="Points">As words, because some count for each objective: "3 for each".</param>
    public sealed record Score(string When, string What, string Points);

    /// <param name="Moves">How many normal moves it needs at least to get from the home objective to the middle.</param>
    public sealed record Reach(string Unit, int Move, int Moves);

    /// <param name="Map">Goes into <c>/battlefield/maps/{id}</c>.</param>
    /// <param name="HomeDistance">Inches in a straight line from the home objective to the middle. Null when the position is unknown.</param>
    public sealed record Table(string Deployment, string Map, double? HomeDistance)
    {
        /// <summary>Each unit of the army once. Empty when the distance is unknown.</summary>
        public required IReadOnlyList<Reach> Reach { get; init; }
    }

    /// <param name="Opponent">The disposition the opponent plays.</param>
    public sealed record Matchup(string Opponent, string Mission)
    {
        public required IReadOnlyList<Score> Scoring { get; init; }

        public GetUnit.Example? Example { get; init; }

        public required IReadOnlyList<Table> Tables { get; init; }
    }

    /// <summary>A secondary mission in our own words.</summary>
    public sealed record Secondary(string Name, string Means)
    {
        public required IReadOnlyList<Score> Scoring { get; init; }

        public GetUnit.Example? Example { get; init; }
    }

    /// <param name="Disposition">What the player's own list plays, in the player's language. Null when nothing is known about it.</param>
    public sealed record Response(string? Disposition, IReadOnlyList<Matchup> Matchups, IReadOnlyList<Secondary> Secondaries)
    {
        public static readonly Response Nothing = new(null, [], []);
    }

    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/battlefield", Handle).WithName("getBattlefield").WithTags("Battlefield");

    private static async Task<Results<Ok<Response>, ProblemHttpResult>> Handle(ArmySource source, BattlefieldBook book, CancellationToken ct) =>
        Result.Ok(await book.ForAsync(await source.LoadKnownAsync(ct), ct)).ToHttp();
}
