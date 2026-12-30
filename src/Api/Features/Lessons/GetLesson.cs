using Api.Common;
using Api.Features.Armies;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Features.Lessons;

public static class GetLesson
{
    /// <summary>Unit, weapon and target only count in the lessons about attacks.</summary>
    public sealed record Request(string Id, string? Unit, string? Weapon, string? Target);

    public sealed record Stat(string Label, string Value);

    /// <summary>A unit on stage, with the numbers of its datasheet.</summary>
    public sealed record Actor(string Id, string Name, string Kind, int Models, IReadOnlyList<Stat> Stats);

    /// <summary>The attack on stage, so the player can change it.</summary>
    public sealed record Choice(bool Melee, string Unit, string Weapon, string Target);

    public sealed record Response(string Id, string Title, string? Drill, IReadOnlyList<Actor> Cast, IReadOnlyList<Step> Steps)
    {
        public Choice? Choice { get; init; }
    }

    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/lessons/{id}", Handle).ProducesProblem(404).WithName("getLesson").WithTags("Lessons");

    private static Results<Ok<Response>, ProblemHttpResult> Handle([AsParameters] Request request, ArmyFolder folder) =>
        Build(request, new Scene(folder.Load(), Random.Shared)).ToHttp();

    /// <summary>An error when the lesson, a unit or a usable weapon does not exist.</summary>
    public static Result<Response> Build(Request request, Scene scene)
    {
        if (Lesson.For(scene.Army).FirstOrDefault(l => l.Id == request.Id) is not { } lesson) return Lesson.Missing;
        if (lesson.Melee is { } melee)
        {
            if (!scene.Choose(melee, request).Get(out var attack, out var error)) return error;
            scene = scene with { Attack = attack };
        }

        return new Response(lesson.Id, lesson.Title, lesson.Drill, [.. lesson.Cast(scene).Select(Describe)], [.. lesson.Steps(scene)])
        {
            Choice = scene.Attack is { } chosen ? new(chosen.Weapon.Melee, chosen.Attacker.Id, chosen.Weapon.Name, chosen.Target.Id) : null,
        };
    }

    private static Actor Describe(Unit unit)
    {
        var stats = unit.Stats;
        List<Stat> numbers = [new("M", $"{stats.Move}\""), new("T", $"{stats.Toughness}"), new("SV", $"{stats.Save}+")];
        if (stats.Invulnerable is { } ward) numbers.Add(new("INV", $"{ward}+"));
        return new(unit.Id, unit.Name, unit.Kind, unit.Models,
            [.. numbers, new("W", $"{stats.Wounds}"), new("LD", $"{stats.Leadership}+"), new("OC", $"{stats.Control}")]);
    }
}
