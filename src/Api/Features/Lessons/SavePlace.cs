using Api.Common;
using Api.Data;
using Api.Features.Armies;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Api.Features.Lessons;

public static class SavePlace
{
    /// <summary>Unit, weapon and target only count in the lessons about attacks, as in <see cref="GetLesson"/>. The whole turn keeps its enemy as the target.</summary>
    public sealed record Request(string Id, string? Unit, string? Weapon, string? Target, [FromBody] Place Place);

    public static void Map(IEndpointRouteBuilder app) =>
        app.MapPut("/lessons/{id}/place", Handle)
            .ProducesProblem(400)
            .ProducesProblem(404)
            .WithName("savePlace")
            .WithTags("Lessons");

    private static async Task<Results<NoContent, ProblemHttpResult>> Handle([AsParameters] Request request, Handler handler, CancellationToken ct) =>
        (await handler.HandleAsync(request, ct)).ToHttp();

    public sealed class Handler(ArmySource source, ILessonRepository lessons)
    {
        public async Task<Result<Done>> HandleAsync(Request request, CancellationToken ct)
        {
            var wanted = new GetLesson.Request(request.Id, request.Unit, request.Weapon, request.Target);
            var scene = new Scene(await source.LoadAsync(ct), new Random(request.Place.Seed)) { Opponents = await source.LoadOpponentsAsync(ct) };
            if (!GetLesson.Build(wanted, scene).Get(out var lesson, out var error))
                return error;

            if (!request.Place.Fits(lesson.Steps))
                return new Error(ErrorKind.Invalid, "place", T("This place does not fit the lesson.", "Este punto no corresponde a la lección."));

            return await lessons.SavePlaceAsync(new LessonPlace
            {
                PlayerId = Player.LocalId,
                LessonId = request.Id,
                Seed = request.Place.Seed,
                Step = request.Place.Step,
                Steps = lesson.Steps.Count,
                Picks = [.. request.Place.Picks],
                Rolled = [.. request.Place.Rolled],
                Unit = lesson.Choice?.Unit,
                Weapon = lesson.Choice?.Weapon,
                Target = GetLesson.SavedTarget(lesson),
            }, ct);
        }
    }
}
