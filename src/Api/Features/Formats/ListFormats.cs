using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Features.Formats;

public static class ListFormats
{
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/formats", Handle).WithName("listFormats").WithTags("Formats");

    private static Ok<IReadOnlyList<GameFormat>> Handle() => TypedResults.Ok(GameFormat.All);
}
