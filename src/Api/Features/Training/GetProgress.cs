using Api.Features.Formats;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Features.Training;

public static class GetProgress
{
    /// <summary>How much of a card's points each box is worth. A first correct answer already counts.</summary>
    private static readonly double[] BoxWorth = [0, 0.4, 0.6, 0.75, 0.9, 1];

    public sealed record SkillProgress(string Id, string Name, string Pitch, int Cards, int Seen, int Due, int Percent)
    {
        /// <summary>The lesson that explains it step by step.</summary>
        public required string Lesson { get; init; }
    }

    public sealed record Response(
        int ArmyPoints, int GoalPoints, int Xp, int Streak, int BestStreak, IReadOnlyList<SkillProgress> Skills);

    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/training/progress", Handle).WithName("getProgress").WithTags("Training");

    private static async Task<Ok<Response>> Handle(Handler handler, CancellationToken ct) =>
        TypedResults.Ok(await handler.HandleAsync(ct));

    public sealed class Handler(ITrainingRepository training, TimeProvider clock)
    {
        public async Task<Response> HandleAsync(CancellationToken ct)
        {
            var player = await training.GetPlayerAsync(ct);
            var memories = await training.ListMemoriesAsync(ct);
            var goal = GameFormat.Incursion.Points;
            var skills = Skill.All.Select(s => Summarise(s, memories)).ToList();

            return new Response(ArmyPoints(memories, goal), goal, player.Xp, player.Streak, player.BestStreak, skills);
        }

        private SkillProgress Summarise(Skill skill, IReadOnlyList<CardMemory> memories)
        {
            var now = clock.GetUtcNow();
            var cards = CardLibrary.Cards.Values.Count(c => c.Skill == skill.Id);
            var seen = memories.Where(m => CardLibrary.Cards.GetValueOrDefault(m.CardKey)?.Skill == skill.Id).ToList();

            return new SkillProgress(
                skill.Id, skill.Name, skill.Pitch, cards, seen.Count,
                seen.Count(m => m.DueAt <= now), (int)(100 * seen.Sum(m => BoxWorth[m.Box]) / cards))
            {
                Lesson = skill.Lesson,
            };
        }
    }

    /// <summary>Mastery turned into points: knowing every card by heart fields the full army.</summary>
    public static int ArmyPoints(IReadOnlyList<CardMemory> memories, int goal)
    {
        var known = memories.Where(m => CardLibrary.Cards.ContainsKey(m.CardKey)).Sum(m => BoxWorth[m.Box]);
        return (int)(goal * known / CardLibrary.Cards.Count);
    }
}
