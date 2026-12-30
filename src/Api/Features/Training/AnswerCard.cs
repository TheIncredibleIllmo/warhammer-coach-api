using Api.Common;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Features.Training;

public static class AnswerCard
{
    public const int LongestOption = 40;

    public sealed record Request(string CardKey, string Choice);

    public sealed record Response(bool Correct, string Answer, string Why, string Rule, int XpEarned, int Streak);

    public sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(r => r.CardKey).NotEmpty().MaximumLength(60);
            RuleFor(r => r.Choice).NotEmpty().MaximumLength(LongestOption);
            RuleFor(r => r.Choice)
                .Must((request, choice) => CardLibrary.Cards[request.CardKey].Options.Contains(choice))
                .WithMessage(_ => T("Choose one of the card's options.", "Elige una de las opciones de la carta."))
                .When(r => CardLibrary.Cards.ContainsKey(r.CardKey ?? "")); // an unknown card is a 404
        }
    }

    public static void Map(IEndpointRouteBuilder app) =>
        app.MapPost("/training/answers", Handle)
            .AddEndpointFilter<ValidationFilter<Request>>()
            .ProducesValidationProblem()
            .ProducesProblem(404)
            .WithName("answerCard")
            .WithTags("Training");

    private static async Task<Results<Ok<Response>, ProblemHttpResult>> Handle(
        Request request, Handler handler, CancellationToken ct) =>
        (await handler.HandleAsync(request, ct)).ToHttp();

    public sealed class Handler(ITrainingRepository training, TimeProvider clock)
    {
        public async Task<Result<Response>> HandleAsync(Request request, CancellationToken ct)
        {
            if (!CardLibrary.Cards.TryGetValue(request.CardKey, out var card))
            {
                return Error.NotFound("card", T("This card does not exist.", "Esta carta no existe."));
            }

            var correct = request.Choice == card.Answer;
            return await training.ChangePlayerAsync<Response>(async player =>
            {
                var record = await training.GetRecordAsync(card.Key, ct);
                record.Answer(correct, clock.GetUtcNow());
                var earned = player.Score(correct);
                return new Response(correct, card.Answer, card.Why, card.Rule, earned, player.Streak);
            }, ct);
        }
    }
}
