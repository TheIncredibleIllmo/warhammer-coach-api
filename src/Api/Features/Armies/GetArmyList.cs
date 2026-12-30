using System.Text.Json.Serialization;
using Api.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Features.Armies;

/// <summary>The list the player plays, and what we know about it.</summary>
public static class GetArmyList
{
    /// <summary>Practice: the invented army. File: from the rules folder. Saved: pasted by the player, and it goes first.</summary>
    [JsonConverter(typeof(JsonStringEnumConverter<ListSource>))]
    public enum ListSource { Practice, File, Saved }

    /// <param name="Id">Opens the unit guide. Null without a datasheet.</param>
    public sealed record ListUnit(string Name, int? Points, string? Id);

    /// <param name="InUse">False when we know too few of its units: then the lessons use the practice army.</param>
    public sealed record Response(string Name, ListSource Source, bool InUse)
    {
        public int? Points { get; init; }

        public int? Limit { get; init; }

        public string? Detachments { get; init; }

        public required IReadOnlyList<ListUnit> Units { get; init; }
    }

    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/army/list", Handle).WithName("getArmyList").WithTags("Army");

    private static async Task<Results<Ok<Response>, ProblemHttpResult>> Handle(ArmySource source, CancellationToken ct) =>
        Result.Ok(await source.DescribeAsync(ct)).ToHttp();
}
