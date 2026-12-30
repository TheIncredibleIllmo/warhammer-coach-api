using Api.Common;
using Api.Features.Armies;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Features.Training;

public static class StartSession
{
    public sealed record Request(string? Skill, int Size = 10);

    /// <summary>A card without its answer, but with a hint on how to work it out.</summary>
    public sealed record Question(string Key, string Skill, string Text, IReadOnlyList<Fact> Facts, IReadOnlyList<string> Options)
    {
        public required string Help { get; init; }

        /// <summary>The lesson that explains it step by step.</summary>
        public required string Lesson { get; init; }
    }

    public sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(r => r.Size).InclusiveBetween(5, 30).WithMessage(_ => T("Train 5 to 30 cards.", "Entrena de 5 a 30 cartas."));
            RuleFor(r => r.Skill)
                .Must(id => id is null || Skill.All.Any(s => s.Id == id))
                .WithMessage(_ => T("Unknown skill.", "Tema desconocido."));
        }
    }

    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/training/session", Handle)
            .AddEndpointFilter<ValidationFilter<Request>>()
            .ProducesValidationProblem()
            .WithName("startSession")
            .WithTags("Training");

    private static async Task<Results<Ok<IReadOnlyList<Question>>, ProblemHttpResult>> Handle(
        [AsParameters] Request request, Handler handler, CancellationToken ct) =>
        (await handler.HandleAsync(request, ct)).ToHttp();

    public sealed class Handler(ITrainingRepository training, ArmySource source, TimeProvider clock)
    {
        private static readonly Dictionary<string, int> LearningOrder = Skill.All.Select((s, i) => (s.Id, i)).ToDictionary();

        /// <summary>
        /// Due cards first (most missed on top), then new ones in learning order, then whatever is due soonest.
        /// </summary>
        public async Task<Result<IReadOnlyList<Question>>> HandleAsync(Request request, CancellationToken ct)
        {
            var now = clock.GetUtcNow();
            var army = await source.LoadAsync(ct);
            var memories = (await training.ListMemoriesAsync(ct)).ToDictionary(m => m.CardKey);

            return Result.Ok<IReadOnlyList<Question>>([.. CardLibrary.Cards.Values
                .Where(c => request.Skill is null || c.Skill == request.Skill)
                .Select(c => (Card: c, Memory: memories.GetValueOrDefault(c.Key), Shuffle: Random.Shared.Next()))
                .OrderBy(x => x.Memory switch { null => 1, var m when m.DueAt <= now => 0, _ => 2 })
                .ThenByDescending(x => x.Memory?.DueAt <= now ? x.Memory.Misses : 0)
                .ThenBy(x => x.Memory?.DueAt)
                .ThenBy(x => x.Memory is null ? LearningOrder[x.Card.Skill] : 0)
                .ThenBy(x => x.Shuffle)
                .Take(request.Size)
                .Select(x => Ask(x.Card, army))]);
        }

        private static Question Ask(Card card, Army army)
        {
            var skill = Skill.All[LearningOrder[card.Skill]];
            return new Question(card.Key, card.Skill, card.Question, Casting.Cast(card, army), card.Options)
            {
                Help = skill.Help,
                Lesson = skill.Lesson,
            };
        }
    }
}
