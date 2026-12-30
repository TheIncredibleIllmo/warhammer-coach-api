using Api.Common;
using Api.Features.Armies;
using Api.Features.Training;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Features.Lessons;

public static class ListLessons
{
    public sealed record LessonSummary(string Id, string Title, string Pitch, string? Drill, bool Done);

    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/lessons", Handle).ProducesProblem(404).WithName("listLessons").WithTags("Lessons");

    private static async Task<Results<Ok<IReadOnlyList<LessonSummary>>, ProblemHttpResult>> Handle(
        ArmyFolder folder, ITrainingRepository training, CancellationToken ct)
    {
        if (!(await training.GetPlayerAsync(ct)).Get(out var player, out var error)) return error.ToProblem();

        return Result.Ok<IReadOnlyList<LessonSummary>>(
            [.. Lesson.For(folder.Load()).Select(l => new LessonSummary(l.Id, l.Title, l.Pitch, l.Drill, player.LessonsDone.Contains(l.Id)))]).ToHttp();
    }
}
