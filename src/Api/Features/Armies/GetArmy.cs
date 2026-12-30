using Api.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Features.Armies;

public static class GetArmy
{
    public sealed record WeaponChoice(string Name, bool Melee, string? Later);

    public sealed record UnitChoice(string Id, string Name, string Kind, int Models, IReadOnlyList<WeaponChoice> Weapons);

    public sealed record Response(string Name, bool IsYours, IReadOnlyList<UnitChoice> Units);

    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/army", Handle).WithName("getArmy").WithTags("Army");

    private static async Task<Results<Ok<Response>, ProblemHttpResult>> Handle(ArmySource source, CancellationToken ct)
    {
        var army = await source.LoadAsync(ct);
        return Result.Ok(new Response(army.Name, army.IsYours, [.. army.Units.Select(Describe)])).ToHttp();
    }

    private static UnitChoice Describe(Unit unit) =>
        new(unit.Id, unit.Name, unit.Kind, unit.Models, [.. unit.Weapons.Select(w => new WeaponChoice(w.Name, w.Melee, w.Later))]);
}
