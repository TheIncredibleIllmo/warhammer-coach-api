using Api.Common;
using Api.Features.Armies;
using Api.Features.Training;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Features.Lessons;

public static class ListLessons
{
    public sealed record LessonSummary(string Id, string Title, string Pitch, string? Drill, bool Done)
    {
        /// <summary>Set when the player stopped in the middle.</summary>
        public Halfway? Halfway { get; init; }
    }

    /// <param name="Step">The step to go on with, from 1.</param>
    public sealed record Halfway(int Step, int Steps)
    {
        /// <summary>Show this instead of the number of steps, when it is set: the real number gives the dice away.</summary>
        public int? AtMost { get; init; }
    }

    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/lessons", Handle).ProducesProblem(404).WithName("listLessons").WithTags("Lessons");

    public sealed record Services(ITrainingRepository Training, ILessonRepository Lessons);

    private static async Task<Results<Ok<IReadOnlyList<LessonSummary>>, ProblemHttpResult>> Handle(
        ArmySource source, [AsParameters] Services services, CancellationToken ct)
    {
        if (!(await services.Training.GetPlayerAsync(ct)).Get(out var player, out var error)) return error.ToProblem();
        var places = (await services.Lessons.ListPlacesAsync(ct)).ToDictionary(p => p.LessonId);

        var army = await source.LoadAsync(ct);
        var stage = new Scene(army, new Random(0)) { Opponents = await source.LoadOpponentsAsync(ct) };
        return Result.Ok<IReadOnlyList<LessonSummary>>(
            [.. Lesson.For(army).Select(l => new LessonSummary(l.Id, l.Title, l.Pitch, l.Drill, player.LessonsDone.Contains(l.Id))
            {
                Halfway = places.TryGetValue(l.Id, out var place) && GetLesson.Resume(place, stage) is not null
                    ? new Halfway(place.Step + 1, place.Steps) { AtMost = l.AtMost }
                    : null,
            })]).ToHttp();
    }
}
