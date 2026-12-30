using Api.Common;
using Api.Features.Armies;
using Api.Features.Training;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Features.Lessons;

public static class FinishLesson
{
    private const int FirstTimeXp = 50;
    private const int AgainXp = 10;

    public sealed record Response(int XpEarned, bool FirstTime);

    public static void Map(IEndpointRouteBuilder app) =>
        app.MapPost("/lessons/{id}/finish", Handle).ProducesProblem(404).WithName("finishLesson").WithTags("Lessons");

    private static async Task<Results<Ok<Response>, ProblemHttpResult>> Handle(string id, Handler handler, CancellationToken ct) =>
        (await handler.HandleAsync(id, ct)).ToHttp();

    public sealed class Handler(ITrainingRepository training, ArmySource source, ILessonRepository lessons)
    {
        public async Task<Result<Response>> HandleAsync(string id, CancellationToken ct)
        {
            // The same list the player sees: the lesson about their army only counts when there is one.
            if (Lesson.For(await source.LoadAsync(ct)).All(l => l.Id != id)) return Lesson.Missing;

            return await training.ChangePlayerAsync<Response>(async player =>
            {
                if (!(await lessons.ForgetPlaceAsync(id, ct)).Get(out _, out var error)) return error;
                var first = !player.LessonsDone.Contains(id);
                if (first) player.LessonsDone.Add(id);

                var earned = first ? FirstTimeXp : AgainXp;
                player.Xp += earned;
                return new Response(earned, first);
            }, ct);
        }
    }
}
