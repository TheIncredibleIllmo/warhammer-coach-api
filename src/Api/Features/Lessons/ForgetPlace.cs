using Api.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Features.Lessons;

/// <summary>Start the lesson again from the first step, with new dice.</summary>
public static class ForgetPlace
{
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapDelete("/lessons/{id}/place", Handle).WithName("forgetPlace").WithTags("Lessons");

    private static async Task<Results<NoContent, ProblemHttpResult>> Handle(string id, ILessonRepository lessons, CancellationToken ct) =>
        (await lessons.ForgetPlaceAsync(id, ct)).ToHttp();
}
