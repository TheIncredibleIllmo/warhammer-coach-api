using Api.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Features.Rules;

public static class GetRule
{
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/rules/{section}", Handle).ProducesProblem(404).WithName("getRule").WithTags("Rules");

    private static async Task<Results<Ok<Rule>, ProblemHttpResult>> Handle(string section, Library library, CancellationToken ct) =>
        RuleBook.Read(section, await library.ReadAsync(ct)).ToHttp();
}
