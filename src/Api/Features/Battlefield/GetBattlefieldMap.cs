using Api.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Features.Battlefield;

/// <summary>The picture of one table, straight from the library.</summary>
public static class GetBattlefieldMap
{
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/battlefield/maps/{id}", Handle).Produces<Stream>(200, "image/png").ProducesProblem(404).WithName("getBattlefieldMap").WithTags("Battlefield");

    private static async Task<Results<FileContentHttpResult, ProblemHttpResult>> Handle(string id, BattlefieldBook book, CancellationToken ct) =>
        (await book.MapAsync(id, ct)).Get(out var picture, out var error)
            ? TypedResults.Bytes(picture, "image/png")
            : error.ToProblem();
}
