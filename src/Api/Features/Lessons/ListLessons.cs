using Api.Features.Armies;
using Api.Features.Training;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Features.Lessons;

public static class ListLessons
{
    public sealed record LessonSummary(string Id, string Title, string Pitch, string? Drill, bool Done);

    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/lessons", Handle).WithName("listLessons").WithTags("Lessons");

    private static async Task<Ok<IReadOnlyList<LessonSummary>>> Handle(
        ArmyFolder folder, ITrainingRepository training, CancellationToken ct)
    {
        var done = (await training.GetPlayerAsync(ct)).LessonsDone;
        return TypedResults.Ok<IReadOnlyList<LessonSummary>>(
            [.. Lesson.For(folder.Load()).Select(l => new LessonSummary(l.Id, l.Title, l.Pitch, l.Drill, done.Contains(l.Id)))]);
    }
}
