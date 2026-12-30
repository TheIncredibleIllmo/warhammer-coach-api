using Api.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Features.Armies;

/// <summary>Back to the list in the rules folder, or to the practice army. Also fine when nothing was saved.</summary>
public static class ForgetArmyList
{
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapDelete("/army/list", Handle).ProducesProblem(404).WithName("forgetArmyList").WithTags("Army");

    private static async Task<Results<NoContent, ProblemHttpResult>> Handle(ArmySource source, CancellationToken ct) =>
        (await source.ForgetAsync(ct)).ToHttp();
}
