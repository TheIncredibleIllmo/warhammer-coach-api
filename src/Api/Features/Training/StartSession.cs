using Api.Common;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Features.Training;

public static class StartSession
{
    public sealed record Request(string? Skill, int Size = 10);

    /// <summary>A card without its answer.</summary>
    public sealed record Question(
        string Key, string Skill, string Text, IReadOnlyList<Fact> Facts, IReadOnlyList<string> Options);

    public sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(r => r.Size).InclusiveBetween(5, 30);
            RuleFor(r => r.Skill)
                .Must(id => id is null || Skill.All.Any(s => s.Id == id))
                .WithMessage("Unknown skill.");
        }
    }

    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/training/session", Handle)
            .AddEndpointFilter<ValidationFilter<Request>>()
            .ProducesValidationProblem()
            .WithName("startSession")
            .WithTags("Training");

    private static async Task<Ok<IReadOnlyList<Question>>> Handle(
        [AsParameters] Request request, Handler handler, CancellationToken ct) =>
        TypedResults.Ok(await handler.HandleAsync(request, ct));

    public sealed class Handler(ITrainingRepository training, TimeProvider clock)
    {
        /// <summary>Due cards first (most missed on top), then new ones, then whatever is due soonest.</summary>
        public async Task<IReadOnlyList<Question>> HandleAsync(Request request, CancellationToken ct)
        {
            var now = clock.GetUtcNow();
            var memories = (await training.ListMemoriesAsync(ct)).ToDictionary(m => m.CardKey);

            return CardLibrary.Cards.Values
                .Where(c => request.Skill is null || c.Skill == request.Skill)
                .Select(c => (Card: c, Memory: memories.GetValueOrDefault(c.Key), Shuffle: Random.Shared.Next()))
                .OrderBy(x => x.Memory switch { null => 1, var m when m.DueAt <= now => 0, _ => 2 })
                .ThenByDescending(x => x.Memory?.DueAt <= now ? x.Memory.Misses : 0)
                .ThenBy(x => x.Memory?.DueAt)
                .ThenBy(x => x.Shuffle)
                .Take(request.Size)
                .Select(x => new Question(x.Card.Key, x.Card.Skill, x.Card.Question, x.Card.Facts, x.Card.Options))
                .ToList();
        }
    }
}
