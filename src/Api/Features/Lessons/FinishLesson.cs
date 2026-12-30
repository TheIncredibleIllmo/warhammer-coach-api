using Api.Features.Training;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Features.Lessons;

public static class FinishLesson
{
    private const int FirstTimeXp = 50;
    private const int AgainXp = 10;

    public sealed record Response(int XpEarned, bool FirstTime);

    public static void Map(IEndpointRouteBuilder app) =>
        app.MapPost("/lessons/{id}/finish", Handle).WithName("finishLesson").WithTags("Lessons");

    private static async Task<Results<Ok<Response>, NotFound>> Handle(string id, ITrainingRepository training, CancellationToken ct)
    {
        if (Lesson.All.All(l => l.Id != id)) return TypedResults.NotFound();

        return TypedResults.Ok(await training.ChangePlayerAsync(player =>
        {
            var first = !player.LessonsDone.Contains(id);
            if (first) player.LessonsDone.Add(id);

            var earned = first ? FirstTimeXp : AgainXp;
            player.Xp += earned;
            return Task.FromResult(new Response(earned, first));
        }, ct));
    }
}
