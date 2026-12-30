using Api.Common;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Features.Armies;

public static class SaveArmyList
{
    public const int Longest = 20_000;

    public sealed record Request(string Text);

    public sealed class Validator : AbstractValidator<Request>
    {
        public Validator() =>
            RuleFor(r => r.Text)
                .NotEmpty().WithMessage(_ => T("Paste your list first.", "Primero pega tu lista."))
                .MaximumLength(Longest).WithMessage(_ => T("This is too long for an army list.", "Esto es demasiado largo para una lista de ejército."))
                .Must(text => text?.Contains('\0') != true).WithMessage(_ => ArmySource.NoList.Message); // the database cannot store it
    }

    public static void Map(IEndpointRouteBuilder app) =>
        app.MapPut("/army/list", Handle)
            .AddEndpointFilter<ValidationFilter<Request>>()
            .ProducesValidationProblem()
            .WithName("saveArmyList")
            .WithTags("Army");

    /// <summary>Answers with the same as <see cref="GetArmyList"/>, so the player sees at once what we understood.</summary>
    private static async Task<Results<Ok<GetArmyList.Response>, ProblemHttpResult>> Handle(Request request, ArmySource source, CancellationToken ct) =>
        (await source.SaveAsync(request.Text, ct)).ToHttp();
}
