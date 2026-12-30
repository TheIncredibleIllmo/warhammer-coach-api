using Api.Common;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Features.Players;

public static class SavePlayer
{
    public static readonly string[] Factions = ["space-marines", "custodes", "imperial-knights"];

    public sealed record Request(string Callsign, string Faction, int CardsPerSession);

    public sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(r => r.Callsign).NotEmpty().MaximumLength(30);
            RuleFor(r => r.Faction).Must(Factions.Contains).WithMessage("Choose one of the available factions.");
            RuleFor(r => r.CardsPerSession).InclusiveBetween(5, 30);
        }
    }

    public static void Map(IEndpointRouteBuilder app) =>
        app.MapPut("/player", Handle)
            .AddEndpointFilter<ValidationFilter<Request>>()
            .ProducesValidationProblem()
            .WithName("savePlayer")
            .WithTags("Player");

    private static async Task<NoContent> Handle(Request request, IPlayerRepository players, CancellationToken ct)
    {
        await players.SaveAsync(request, ct);
        return TypedResults.NoContent();
    }
}
