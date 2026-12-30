using Api.Common;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Features.Training;

public static class AnswerCard
{
    public sealed record Request(string CardKey, string Choice);

    public sealed record Response(bool Correct, string Answer, string Why, string Rule, int XpEarned, int Streak);

    public sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(r => r.CardKey).NotEmpty().MaximumLength(60);
            RuleFor(r => r.Choice).NotEmpty().MaximumLength(20);
        }
    }

    public static void Map(IEndpointRouteBuilder app) =>
        app.MapPost("/training/answers", Handle)
            .AddEndpointFilter<ValidationFilter<Request>>()
            .ProducesValidationProblem()
            .WithName("answerCard")
            .WithTags("Training");

    private static async Task<Results<Ok<Response>, NotFound>> Handle(
        Request request, Handler handler, CancellationToken ct) =>
        await handler.HandleAsync(request, ct) is { } response ? TypedResults.Ok(response) : TypedResults.NotFound();

    public sealed class Handler(ITrainingRepository training, TimeProvider clock)
    {
        /// <summary>Returns null when the card does not exist.</summary>
        public async Task<Response?> HandleAsync(Request request, CancellationToken ct)
        {
            if (!CardLibrary.Cards.TryGetValue(request.CardKey, out var card)) return null;

            var correct = request.Choice == card.Answer;
            var player = await training.GetPlayerAsync(ct);
            var record = await training.GetRecordAsync(card.Key, ct);

            record.Answer(correct, clock.GetUtcNow());
            var earned = player.Score(correct);
            await training.SaveChangesAsync(ct);

            return new Response(correct, card.Answer, card.Why, card.Rule, earned, player.Streak);
        }
    }
}
