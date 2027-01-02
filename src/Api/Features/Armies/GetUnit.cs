using System.Text.Json.Serialization;
using Api.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Features.Armies;

/// <summary>Everything about one unit of the player's army, in plain words.</summary>
public static class GetUnit
{
    /// <summary>One number and what it is for.</summary>
    public sealed record StatLine(string Label, string Value, string Means);

    /// <param name="Rule">Section of the core rules, or null when it is not in them.</param>
    public sealed record Keyword(string Name, string Means, string? Rule)
    {
        /// <summary>With the numbers of the weapon that has it. Null when we have no case.</summary>
        public Example? Example { get; init; }

        public IReadOnlyList<Word> Words { get; init; } = [];
    }

    /// <summary>A game word that an explanation uses, for a small window of its own: "mortal wounds".</summary>
    public sealed record Word(string Name, string Means)
    {
        /// <summary>When the word stands for a choice: each thing the player can pick, and what it does.</summary>
        public IReadOnlyList<WordChoice> Choices { get; init; } = [];
    }

    public sealed record WordChoice(string Name, string Means);

    /// <summary>How much of the target usually goes: at least half of it, at least a quarter, less, or nothing at all.</summary>
    [JsonConverter(typeof(JsonStringEnumConverter<Strength>))]
    public enum Strength { Strong, Fair, Weak, None }

    /// <summary>What the weapon usually does to one typical kind of target.</summary>
    /// <param name="Facts">The numbers of the target, in words.</param>
    /// <param name="Result">"Usually removes 3 of 5 models". "Usually" is the most that happens in at least half of all cases.</param>
    public sealed record Against(string Target, string Facts, string Result)
    {
        public required Strength Strength { get; init; }

        /// <summary>The average part of the target that goes, from 0 to 1. To compare the modes of one weapon, not to show.</summary>
        public required double Share { get; init; }

        /// <summary>The first target with the largest <see cref="Share"/>. Never for <see cref="Strength.None"/>.</summary>
        public required bool Best { get; init; }
    }

    /// <summary>One weapon profile. <paramref name="Count"/> is 0 when the unit could carry it but does not.</summary>
    /// <param name="InWords">The whole line of numbers as one sentence.</param>
    public sealed record Profile(string Name, int Count, string InWords)
    {
        public required bool Melee { get; init; }

        /// <summary>The weapon without its mode. Profiles with the same one are a single weapon: the player picks one mode.</summary>
        public required string Weapon { get; init; }

        /// <summary>"Supercharge" for "Plasma Gun - Supercharge". Null when the weapon has one way to attack.</summary>
        public string? Mode { get; init; }

        public required IReadOnlyList<StatLine> Stats { get; init; }

        public required IReadOnlyList<Keyword> Keywords { get; init; }

        /// <summary>For all of them together, or for one when the unit carries none.</summary>
        public required IReadOnlyList<Against> Against { get; init; }

        /// <summary>Abilities the results leave out.</summary>
        public required IReadOnlyList<string> NotCounted { get; init; }
    }

    /// <param name="Text">As printed on the datasheet, in English.</param>
    /// <param name="Plain">In our own words, when there is a note about it.</param>
    public sealed record Ability(string Name, string Text, string? Plain);

    /// <summary>One die of an example. <paramref name="Works"/> says whether the ability, or the roll, comes off.</summary>
    public sealed record ExampleDie(int Value, bool Works, string Note);

    /// <summary>A worked sum: "You shoot at 5 enemy models", "3 attacks + 1 from BLAST", "4 dice".</summary>
    public sealed record ExampleSum(string When, string Parts, string Result);

    /// <summary>What happens up to <paramref name="Mark"/> inches, and from there to <paramref name="End"/>.</summary>
    public sealed record ExampleDistance(double Mark, double End, string Near, string Far);

    /// <summary>One small case with real numbers. Sums may stand beside a distance; otherwise at most one picture is set.</summary>
    public sealed record Example(string Text)
    {
        public IReadOnlyList<ExampleDie>? Dice { get; init; }

        public IReadOnlyList<ExampleSum>? Sums { get; init; }

        public ExampleDistance? Distance { get; init; }
    }

    /// <summary>One ability of the unit, for somebody who has never played. Those of a weapon stand with the weapon.</summary>
    /// <param name="Means">In our own words, or null when there are none yet.</param>
    public sealed record Explained(string Name, string? Means)
    {
        /// <summary>Section of the core rules, or null when it is not in them.</summary>
        public string? Rule { get; init; }

        /// <summary>As printed on the datasheet, in English. Null for abilities of the core rules.</summary>
        public string? Text { get; init; }

        public Example? Example { get; init; }

        public IReadOnlyList<Word> Words { get; init; } = [];
    }

    public sealed record Response(string Id, string Name, string Kind)
    {
        public required int Models { get; init; }

        public required IReadOnlyList<StatLine> Stats { get; init; }

        /// <summary>What it carries first.</summary>
        public required IReadOnlyList<Profile> Weapons { get; init; }

        public required IReadOnlyList<string> Swaps { get; init; }

        public required IReadOnlyList<Keyword> Core { get; init; }

        public required IReadOnlyList<Ability> Abilities { get; init; }

        /// <summary>Every ability once: those of the datasheet, then the core ones.</summary>
        public required IReadOnlyList<Explained> Explained { get; init; }
    }

    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/army/units/{id}", Handle).ProducesProblem(404).WithName("getUnit").WithTags("Army");

    private static async Task<Results<Ok<Response>, ProblemHttpResult>> Handle(string id, ArmySource source, CancellationToken ct) =>
        UnitGuide.For(await source.LoadWithAsync(id, ct), id).ToHttp();
}
