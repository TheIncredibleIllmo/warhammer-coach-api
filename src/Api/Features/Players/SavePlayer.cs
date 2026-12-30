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
            RuleFor(r => r.Callsign)
                .NotEmpty().WithMessage(_ => T("Enter a callsign.", "Escribe un apodo."))
                .MaximumLength(30).WithMessage(_ => T("Use 30 characters or fewer.", "Usa 30 caracteres o menos."));
            RuleFor(r => r.Faction).Must(Factions.Contains).WithMessage(_ => T("Choose one of the available factions.", "Elige una de las facciones disponibles."));
            RuleFor(r => r.CardsPerSession).InclusiveBetween(5, 30).WithMessage(_ => T("Train 5 to 30 cards.", "Entrena de 5 a 30 cartas."));
        }
    }

    public static void Map(IEndpointRouteBuilder app) =>
        app.MapPut("/player", Handle)
            .AddEndpointFilter<ValidationFilter<Request>>()
            .ProducesValidationProblem()
            .ProducesProblem(404)
            .WithName("savePlayer")
            .WithTags("Player");

    private static async Task<Results<NoContent, ProblemHttpResult>> Handle(
        Request request, IPlayerRepository players, CancellationToken ct) =>
        (await players.SaveAsync(request, ct)).ToHttp();
}
