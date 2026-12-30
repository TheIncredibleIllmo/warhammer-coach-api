using Api.Common;
using Api.Features.Training;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Features.Lessons;

/// <summary>Start the lesson again from the first step, with new dice.</summary>
public static class ForgetPlace
{
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapDelete("/lessons/{id}/place", Handle).ProducesProblem(404).WithName("forgetPlace").WithTags("Lessons");

    public sealed record Services(ITrainingRepository Training, ILessonRepository Lessons);

    /// <summary>With the player locked: a place that is being saved right now is either deleted too, or saved after this.</summary>
    private static async Task<Results<NoContent, ProblemHttpResult>> Handle(string id, [AsParameters] Services services, CancellationToken ct) =>
        (await services.Training.ChangePlayerAsync(_ => services.Lessons.ForgetPlaceAsync(id, ct), ct)).ToHttp();
}
