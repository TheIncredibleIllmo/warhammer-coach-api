using Api.Common;
using Api.Data;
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

        /// <summary>Where the player stopped, or the start of the lesson.</summary>
        public required Place Place { get; init; }
    }

    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/lessons/{id}", Handle).ProducesProblem(404).WithName("getLesson").WithTags("Lessons");

    public sealed record Services(ArmySource Source, ILessonRepository Lessons);

    private static async Task<Results<Ok<Response>, ProblemHttpResult>> Handle(
        [AsParameters] Request request, [AsParameters] Services services, CancellationToken ct) =>
        (await new Handler(services.Source, services.Lessons).HandleAsync(request, ct)).ToHttp();

    public sealed class Handler(ArmySource source, ILessonRepository lessons)
    {
        public async Task<Result<Response>> HandleAsync(Request request, CancellationToken ct)
        {
            var army = await source.LoadAsync(ct);
            var saved = (await lessons.ListPlacesAsync(ct)).FirstOrDefault(p => p.LessonId == request.Id);
            if (saved is not null &&
                ((request.Unit is null && request.Weapon is null && request.Target is null) ||
                 (request.Unit == saved.Unit && request.Weapon == saved.Weapon && request.Target == saved.Target)))
            {
                if (Resume(saved, army) is { } lesson) return lesson;
            }

            var seed = Random.Shared.Next();
            if (!Build(request, new Scene(army, new Random(seed))).Get(out var fresh, out var error)) return error;
            return fresh with { Place = Place.Start(seed) };
        }
    }

    /// <summary>The lesson as the player left it. Null when it has changed since, so they start again.</summary>
    public static Response? Resume(LessonPlace saved, Army army)
    {
        var place = new Place(saved.Seed, saved.Step, saved.Picks) { Rolled = saved.Rolled };
        var wanted = new Request(saved.LessonId, saved.Unit, saved.Weapon, saved.Target);
        return Build(wanted, new Scene(army, new Random(place.Seed))).Get(out var lesson, out _)
            && saved.Steps == lesson.Steps.Count && place.Fits(lesson.Steps)
                ? lesson with { Place = place }
                : null;
    }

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
            Place = Place.Start(0),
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
