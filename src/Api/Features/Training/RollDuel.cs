using Api.Common;
using Api.Features.Training.Decks;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Features.Training;

public sealed record DuelStep(string Name, string Needed, IReadOnlyList<int> Dice);

public static class RollDuel
{
    public sealed record Request(string Key, int Guess);

    public sealed record Response(
        IReadOnlyList<DuelStep> Steps, int Through, double Average, bool Close, int XpEarned);

    public sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(r => r.Key).NotEmpty().MaximumLength(60);
            RuleFor(r => r.Guess).InclusiveBetween(0, 40);
        }
    }

    public static void Map(IEndpointRouteBuilder app) =>
        app.MapPost("/training/duel/rolls", Handle)
            .AddEndpointFilter<ValidationFilter<Request>>()
            .ProducesValidationProblem()
            .WithName("rollDuel")
            .WithTags("Training");

    private static async Task<Results<Ok<Response>, NotFound>> Handle(
        Request request, ITrainingRepository training, CancellationToken ct)
    {
        if (!Duel.All.TryGetValue(request.Key, out var duel)) return TypedResults.NotFound();

        var roll = duel.Roll(Random.Shared);
        var average = duel.Average();
        var close = Math.Abs(request.Guess - average) <= 1;
        var earned = close ? 15 : 5;

        var player = await training.GetPlayerAsync(ct);
        player.Xp += earned;
        await training.SaveChangesAsync(ct);

        return TypedResults.Ok(new Response(Steps(duel, roll), roll.Through, average, close, earned));
    }

    private static DuelStep[] Steps(Duel duel, DuelRoll roll) =>
    [
        new("Hit", $"{HitDeck.Needed(duel.Skill, cover: false)}+", roll.Hit),
        new("Wound", $"{WoundDeck.Needed(duel.Strength, duel.Toughness)}+", roll.Wound),
        new("Save", SaveDeck.Needed(duel.Save) is { } needed ? $"{needed}+" : Dice.NoSave, roll.Save),
    ];
}
