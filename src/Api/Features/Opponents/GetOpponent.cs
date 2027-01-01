using System.Text.Json.Serialization;
using Api.Common;
using Api.Features.Armies;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Features.Opponents;

/// <summary>One enemy army: what to watch out for, and who of the player's units hurts each enemy most.</summary>
public static class GetOpponent
{
    /// <summary>The one thing to know about an enemy unit. The first that fits, in this order.</summary>
    [JsonConverter(typeof(JsonStringEnumConverter<Danger>))]
    public enum Danger
    {
        /// <summary>A character that can join a squad.</summary>
        Leader,

        /// <summary>A vehicle or a monster.</summary>
        Big,

        /// <summary>It carries a weapon that shoots 36" or more.</summary>
        FarShot,

        /// <summary>It moves 9" or more.</summary>
        Fast,

        /// <summary>10 models or more with 1 wound each.</summary>
        Crowd,

        /// <summary>Everything else.</summary>
        Tough,
    }

    /// <summary>A unit of the player against this enemy, with everything in range. An average over many rolls.</summary>
    /// <param name="Wounds">Rounded, and never more than the enemy has. 0 means less than one.</param>
    public sealed record Answer(string Unit, string Name, bool Melee)
    {
        /// <summary>Its job on the plan page.</summary>
        public required GetPlan.Role Role { get; init; }

        public required int Wounds { get; init; }

        /// <summary>Abilities of its weapons that the average leaves out. They can make it better than the number says.</summary>
        public required IReadOnlyList<string> NotCounted { get; init; }

        /// <summary>The weapon to open the lesson with, or null when the lesson cannot show any of them.</summary>
        public string? Weapon { get; init; }
    }

    /// <summary>One weapon of the enemy, with the numbers as they are printed: "D6" stays "D6".</summary>
    public sealed record EnemyWeapon(string Name, bool Melee)
    {
        public required int Count { get; init; }

        /// <summary>Inches. 0 in melee.</summary>
        public required int Range { get; init; }

        public required string Attacks { get; init; }

        public required int Strength { get; init; }

        /// <summary>How much it weakens a save: 2 is printed as -2.</summary>
        public required int Ap { get; init; }

        public required string Damage { get; init; }
    }

    public sealed record Enemy(string Id, string Name, string Kind)
    {
        public required int Models { get; init; }

        /// <summary>Of the whole unit.</summary>
        public required int Wounds { get; init; }

        public required Danger Danger { get; init; }

        /// <summary>One thing to watch out for, in plain words.</summary>
        public required string WatchOut { get; init; }

        /// <summary>The label of the number behind the danger: "T", "M", "W". Null when it is the number of models, a range or a rule.</summary>
        public string? Lit { get; init; }

        public required IReadOnlyList<GetUnit.StatLine> Stats { get; init; }

        /// <summary>Most damage first: one, or two when the second has abilities that are not counted. Empty when nobody can hurt it.</summary>
        public required IReadOnlyList<Answer> Answers { get; init; }

        public required IReadOnlyList<EnemyWeapon> Weapons { get; init; }

        /// <summary>The names of its own abilities. None of them is counted.</summary>
        public required IReadOnlyList<string> Abilities { get; init; }
    }

    public sealed record Response(string Id, string Name, string Plays)
    {
        public required bool IsReal { get; init; }

        public required IReadOnlyList<Enemy> Units { get; init; }
    }

    public static Error Missing => Error.NotFound("opponent", T("We do not know this army.", "No conocemos este ejército."));

    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/opponents/{id}", Handle).ProducesProblem(404).WithName("getOpponent").WithTags("Opponents");

    private static async Task<Results<Ok<Response>, ProblemHttpResult>> Handle(string id, ArmySource source, CancellationToken ct)
    {
        var opponent = (await source.LoadOpponentsAsync(ct)).FirstOrDefault(o => o.Id == id);
        return (opponent is null ? Missing : Result.Ok(EnemyGuide.For(opponent, await source.LoadAsync(ct)))).ToHttp();
    }
}
