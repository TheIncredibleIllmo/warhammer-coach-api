using Api.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Features.Armies;

/// <summary>Weapon swaps that the datasheets allow and the free points pay for, each with its reason in numbers.</summary>
public static class GetSwaps
{
    /// <summary>The average damage against one kind of enemy, by the weapons that change and nothing else.</summary>
    /// <param name="Target">In words: "a big vehicle".</param>
    /// <param name="Of">All wounds of that enemy.</param>
    public sealed record Change(string Target, double Before, double After, int Of);

    /// <param name="From">What is taken off. Null when the weapon comes on top.</param>
    /// <param name="Count">How many models change.</param>
    public sealed record Swap(string UnitId, string Unit, string? From, string To, int Count)
    {
        /// <summary>For all of them together; less than 0 when it frees points. Null when we do not know the price.</summary>
        public int? Points { get; init; }

        /// <summary>Always the same three enemies, in the same order.</summary>
        public required IReadOnlyList<Change> Changes { get; init; }

        /// <summary>What gets better, and what gets worse, in words.</summary>
        public required string Why { get; init; }

        /// <summary>What the new weapon can cost the player in a match, one sentence each. Mostly empty.</summary>
        public required IReadOnlyList<string> Careful { get; init; }

        /// <summary>Abilities of these weapons that the average leaves out, as printed.</summary>
        public required IReadOnlyList<string> NotCounted { get; init; }
    }

    /// <param name="Spare">Points that are still free. Null when the list does not name its limit.</param>
    public sealed record Response(int? Spare, IReadOnlyList<Swap> Swaps);

    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/army/swaps", Handle).WithName("getSwaps").WithTags("Army");

    private static async Task<Results<Ok<Response>, ProblemHttpResult>> Handle(ArmySource source, CancellationToken ct) =>
        Result.Ok(await source.SwapsAsync(ct)).ToHttp();
}
