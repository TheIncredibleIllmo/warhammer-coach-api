using Api.Common;
using Api.Features.Armies;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Features.Stratagems;

public static class ListStratagems
{
    /// <param name="Units">Your units that can use it. Empty when every unit can.</param>
    public sealed record StratagemAdvice(Stratagem Stratagem, bool Usable, IReadOnlyList<string> Units);

    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/stratagems", Handle).WithName("listStratagems").WithTags("Stratagems");

    private static async Task<Results<Ok<IReadOnlyList<StratagemAdvice>>, ProblemHttpResult>> Handle(ArmySource source, CancellationToken ct)
    {
        var army = await source.LoadAsync(ct);
        return Result.Ok<IReadOnlyList<StratagemAdvice>>([.. Stratagem.All.Concat(army.Notes.Stratagems).Select(s => Advise(s, army))]).ToHttp();
    }

    public static StratagemAdvice Advise(Stratagem stratagem, Army army)
    {
        IReadOnlyList<string> units = [.. army.With([.. stratagem.Needs]).Select(u => u.Name)];
        return new(stratagem, stratagem.Needs.Count == 0 || units.Count > 0, units);
    }
}
