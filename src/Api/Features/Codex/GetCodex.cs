using Api.Common;
using Api.Features.Armies;
using Api.Features.Stratagems;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Features.Codex;

/// <summary>The detachments of the player's codex, those of the own list first.</summary>
public static class GetCodex
{
    /// <param name="Points">Null when the points are not in the library.</param>
    public sealed record Enhancement(GetUnit.Explained Explained, int? Points);

    /// <summary>A stratagem as printed, in English.</summary>
    /// <param name="Cost">In command points. Null when the photo of the page cut it off.</param>
    /// <param name="Certain">False when the cost stands at the edge of a photo, so the player has to look in the book.</param>
    public sealed record PrintedStratagem(string Name, int? Cost, bool Certain)
    {
        public required string When { get; init; }

        public required string Target { get; init; }

        public required string Effect { get; init; }

        /// <summary>In our own words, with the units that can use it. Null when there is no note about it.</summary>
        public ListStratagems.StratagemAdvice? Advice { get; init; }
    }

    /// <param name="Yours">Whether the player's list uses it.</param>
    public sealed record Detachment(string Name, bool Yours)
    {
        public required GetUnit.Explained Rule { get; init; }

        public required IReadOnlyList<Enhancement> Enhancements { get; init; }

        public required IReadOnlyList<PrintedStratagem> Stratagems { get; init; }
    }

    /// <summary>A part of the codex that belongs to no detachment, as printed.</summary>
    public sealed record Section(string Name, string Text);

    public sealed record Response(IReadOnlyList<Detachment> Detachments, IReadOnlyList<Section> ArmyRules);

    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/codex", Handle).WithName("getCodex").WithTags("Codex");

    private static async Task<Results<Ok<Response>, ProblemHttpResult>> Handle(ArmySource source, Library library, CancellationToken ct)
    {
        var army = await source.LoadKnownAsync(ct);
        return Result.Ok(CodexReader.For(army, await library.ReadAsync(ct))).ToHttp();
    }
}
