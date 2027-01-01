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

        /// <summary>Show this instead of the number of steps, when it is set: the real number gives the dice away.</summary>
        public int? AtMost { get; init; }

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
            var stage = new Scene(army, new Random(0)) { Opponents = await source.LoadOpponentsAsync(ct) };
            if (saved is not null &&
                ((request.Unit is null && request.Weapon is null && request.Target is null) ||
                 (request.Unit == saved.Unit && request.Weapon == saved.Weapon && request.Target == saved.Target)))
            {
                if (Resume(saved, stage) is { } lesson) return lesson;
            }

            var seed = Random.Shared.Next();
            if (!Build(request, stage with { Random = new Random(seed) }).Get(out var fresh, out var error)) return error;
            return fresh with { Place = Place.Start(seed) };
        }
    }

    /// <summary>The lesson as the player left it. Null when it has changed since, so they start again.</summary>
    /// <param name="stage">Its dice do not count: the saved seed rolls them again.</param>
    public static Response? Resume(LessonPlace saved, Scene stage)
    {
        var place = new Place(saved.Seed, saved.Step, saved.Picks) { Rolled = saved.Rolled };
        var wanted = new Request(saved.LessonId, saved.Unit, saved.Weapon, saved.Target);
        return Build(wanted, stage with { Random = new Random(place.Seed) }).Get(out var lesson, out _)
            && saved.Steps == lesson.Steps.Count && place.Fits(lesson.Steps) && SavedTarget(lesson) == saved.Target
                ? lesson with { Place = place }
                : null;
    }

    /// <summary>The target a saved place remembers: the attack's target, or the enemy of a whole turn.</summary>
    public static string? SavedTarget(Response lesson) => lesson.Choice?.Target ?? lesson.Cast.ElementAtOrDefault(2)?.Id;

    /// <summary>An error when the lesson, a unit or a usable weapon does not exist.</summary>
    public static Result<Response> Build(Request request, Scene scene)
    {
        if (Lesson.For(scene.Army).FirstOrDefault(l => l.Id == request.Id) is not { } lesson) return Lesson.Missing;
        if (lesson.Melee is { } melee)
        {
            if (!scene.Choose(melee, request).Get(out var attack, out var error)) return error;
            scene = scene with { Attack = attack };
        }

        if (lesson.WholeTurn) scene = scene with { Turn = Turn.Play(scene) };

        string? CastId(int index) => index switch { 1 => scene.Attack?.TargetId, 2 => scene.Turn?.EnemyId, _ => null };
        var cast = lesson.Cast(scene).Select((unit, index) => Describe(unit, CastId(index)));
        return new Response(lesson.Id, lesson.Title, lesson.Drill, [.. cast], [.. lesson.Steps(scene)])
        {
            Place = Place.Start(0),
            AtMost = lesson.AtMost,
            Choice = scene.Attack is { } chosen ? new(chosen.Weapon.Melee, chosen.Attacker.Id, chosen.Weapon.Name, chosen.TargetId) : null,
        };
    }

    private static Actor Describe(Unit unit, string? id)
    {
        var stats = unit.Stats;
        List<Stat> numbers = [new("M", $"{stats.Move}\""), new("T", $"{stats.Toughness}"), new("SV", $"{stats.Save}+")];
        if (stats.Invulnerable is { } ward) numbers.Add(new("INV", $"{ward}+"));
        return new(id ?? unit.Id, unit.Name, unit.Kind, unit.Models,
            [.. numbers, new("W", $"{stats.Wounds}"), new("LD", $"{stats.Leadership}+"), new("OC", $"{stats.Control}")]);
    }
}
