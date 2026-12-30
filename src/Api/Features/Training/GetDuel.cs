using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Features.Training;

public static class GetDuel
{
    public sealed record Response(string Key, IReadOnlyList<Fact> Facts, int Attacks);

    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/training/duel", Handle)
            .WithName("getDuel")
            .WithTags("Training");

    /// <param name="after">The duel just played, so the next one is always different.</param>
    private static Ok<Response> Handle(string? after)
    {
        var duels = Duel.All.Values.Where(d => d.Key != after).ToArray();
        var duel = duels[Random.Shared.Next(duels.Length)];
        return TypedResults.Ok(new Response(duel.Key, Facts(duel), duel.Attacks));
    }

    private static List<Fact> Facts(Duel duel)
    {
        var (save, ap, invulnerable) = duel.Save;
        List<Fact> facts =
        [
            new("Attacks", $"{duel.Attacks}"),
            new("Ballistic Skill", $"{duel.Skill}+"),
            new("Strength", $"{duel.Strength}"),
            new("Toughness", $"{duel.Toughness}"),
            new("Save", $"{save}+"),
            new("AP", ap == 0 ? "0" : $"-{ap}"),
        ];
        if (invulnerable is { } value) facts.Add(new("Invulnerable", $"{value}+"));
        return facts;
    }
}
