using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Features.Armies;

public static class GetArmy
{
    public sealed record WeaponChoice(string Name, bool Melee, string? Later);

    public sealed record UnitChoice(string Id, string Name, string Kind, int Models, IReadOnlyList<WeaponChoice> Weapons);

    public sealed record Response(string Name, bool IsYours, IReadOnlyList<UnitChoice> Units);

    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/army", Handle).WithName("getArmy").WithTags("Army");

    private static Ok<Response> Handle(ArmyFolder folder)
    {
        var army = folder.Load();
        return TypedResults.Ok(new Response(army.Name, army.IsYours, [.. army.Units.Select(Describe)]));
    }

    private static UnitChoice Describe(Unit unit) =>
        new(unit.Id, unit.Name, unit.Kind, unit.Models, [.. unit.Weapons.Select(w => new WeaponChoice(w.Name, w.Melee, w.Later))]);
}
