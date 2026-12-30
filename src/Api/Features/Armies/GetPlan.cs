using System.Text.Json.Serialization;
using Api.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Features.Armies;

/// <summary>How to play the army of the lessons: a job for each unit, and what the list can and cannot deal with.</summary>
public static class GetPlan
{
    /// <summary>The main job of a unit. The first one that fits, in this order.</summary>
    [JsonConverter(typeof(JsonStringEnumConverter<Role>))]
    public enum Role
    {
        /// <summary>A character: it makes the squad it joins better.</summary>
        Lead,

        /// <summary>A transport.</summary>
        Carry,

        /// <summary>The best damage of the army against a big vehicle.</summary>
        Hunt,

        /// <summary>It counts most on objectives.</summary>
        Hold,

        /// <summary>It does more damage in combat than by shooting.</summary>
        Fight,

        /// <summary>It does most of its damage by shooting.</summary>
        Shoot,
    }

    /// <param name="Why">The numbers behind the job, in one sentence.</param>
    /// <param name="Do">What to do with it in a match, in one or two sentences.</param>
    public sealed record Job(string Id, string Name, Role Role)
    {
        public required string Why { get; init; }

        public required string Do { get; init; }
    }

    /// <summary>One question about the whole list.</summary>
    /// <param name="Answer">With the numbers, and with advice when it is not covered.</param>
    public sealed record Check(string Question, bool Covered, string Answer)
    {
        /// <summary>The units that help most, best first, three at most.</summary>
        public required IReadOnlyList<string> Units { get; init; }
    }

    public sealed record Response(string Name, bool IsYours)
    {
        /// <summary>One for each unit, in the order of the list. Two equal squads are two jobs.</summary>
        public required IReadOnlyList<Job> Jobs { get; init; }

        public required IReadOnlyList<Check> Checks { get; init; }
    }

    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/army/plan", Handle).WithName("getPlan").WithTags("Army");

    private static async Task<Results<Ok<Response>, ProblemHttpResult>> Handle(ArmySource source, CancellationToken ct) =>
        Result.Ok(ArmyPlan.For(await source.LoadAsync(ct))).ToHttp();
}
