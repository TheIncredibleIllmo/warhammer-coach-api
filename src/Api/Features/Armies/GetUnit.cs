using Api.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Features.Armies;

/// <summary>Everything about one unit of the player's army, in plain words.</summary>
public static class GetUnit
{
    /// <summary>One number and what it is for.</summary>
    public sealed record StatLine(string Label, string Value, string Means);

    /// <param name="Rule">Section of the core rules, or null when it is not in them.</param>
    public sealed record Keyword(string Name, string Means, string? Rule);

    /// <summary>How much damage it does on average to one typical kind of target.</summary>
    /// <param name="Best">The kind of target it does most to.</param>
    public sealed record Against(string Target, double Damage, bool Best);

    /// <summary>One weapon profile. <paramref name="Count"/> is 0 when the unit could carry it but does not.</summary>
    /// <param name="InWords">The whole line of numbers as one sentence.</param>
    public sealed record Profile(string Name, int Count, string InWords)
    {
        public required bool Melee { get; init; }

        public required IReadOnlyList<StatLine> Stats { get; init; }

        public required IReadOnlyList<Keyword> Keywords { get; init; }

        /// <summary>For all of them together, or for one when the unit carries none.</summary>
        public required IReadOnlyList<Against> Against { get; init; }

        /// <summary>Abilities the averages leave out.</summary>
        public required IReadOnlyList<string> NotCounted { get; init; }
    }

    /// <param name="Text">As printed on the datasheet, in English.</param>
    /// <param name="Plain">In our own words, when there is a note about it.</param>
    public sealed record Ability(string Name, string Text, string? Plain);

    /// <summary>One die of an example. <paramref name="Works"/> says whether the ability, or the roll, comes off.</summary>
    public sealed record ExampleDie(int Value, bool Works, string Note);

    public sealed record ExampleBar(string Label, double Value, bool Best);

    /// <summary>What happens up to <paramref name="Mark"/> inches, and from there to <paramref name="End"/>.</summary>
    public sealed record ExampleDistance(double Mark, double End, string Near, string Far);

    /// <summary>One small case with real numbers. At most one of the three pictures is set.</summary>
    public sealed record Example(string Text)
    {
        public IReadOnlyList<ExampleDie>? Dice { get; init; }

        public IReadOnlyList<ExampleBar>? Bars { get; init; }

        public ExampleDistance? Distance { get; init; }
    }

    /// <summary>One ability of the unit or of a weapon it carries, for somebody who has never played.</summary>
    /// <param name="Means">In our own words, or null when there are none yet.</param>
    public sealed record Explained(string Name, string? Means)
    {
        /// <summary>Section of the core rules, or null when it is not in them.</summary>
        public string? Rule { get; init; }

        /// <summary>As printed on the datasheet, in English. Null for abilities of the core rules.</summary>
        public string? Text { get; init; }

        /// <summary>The weapons that have it. Empty when the whole unit has it.</summary>
        public required IReadOnlyList<string> Weapons { get; init; }

        public Example? Example { get; init; }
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

        /// <summary>Every ability once: those of the datasheet, the core ones, then those of the weapons it carries.</summary>
        public required IReadOnlyList<Explained> Explained { get; init; }
    }

    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/army/units/{id}", Handle).ProducesProblem(404).WithName("getUnit").WithTags("Army");

    private static async Task<Results<Ok<Response>, ProblemHttpResult>> Handle(string id, ArmySource source, CancellationToken ct) =>
        UnitGuide.For(await source.LoadWithAsync(id, ct), id).ToHttp();
}
