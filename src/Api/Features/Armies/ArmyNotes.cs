using System.Text.Json;
using Api.Common;
using Api.Features.Lessons;
using Api.Features.Stratagems;

namespace Api.Features.Armies;

/// <summary>
/// What only this army can do: a lesson and stratagems, checked by hand. They come from the owner's codex, so they
/// stay in <c>army-notes.json</c> beside the datasheets and never enter the repo.
/// </summary>
public sealed record ArmyNotes(IReadOnlyList<Step> Steps, IReadOnlyList<Stratagem> Stratagems)
{
    public static readonly ArmyNotes None = new([], []);

    /// <summary>Abilities of datasheets in plain words, by the name on the datasheet. Upper and lower case are the same.</summary>
    public IReadOnlyDictionary<string, string> Abilities { get; init; } = new Dictionary<string, string>();

    /// <summary>One small case for an ability of a datasheet, by the same name. They are ours, not from the codex.</summary>
    public IReadOnlyDictionary<string, GetUnit.Example> Examples { get; init; } = new Dictionary<string, GetUnit.Example>();

    /// <summary>Words of this army that a beginner does not know, such as a choice the codex gives. See <see cref="Glossary"/>.</summary>
    public IReadOnlyList<Glossary.Entry> Words { get; init; } = [];

    /// <summary>A step without a title, or a title that is null, is an error and not an empty title.</summary>
    private static readonly JsonSerializerOptions Strict =
        new(JsonSerializerDefaults.Web) { RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true };

    private sealed record Content(IReadOnlyList<Step?>? Steps = null, IReadOnlyList<Stratagem?>? Stratagems = null, Dictionary<string, string>? Abilities = null)
    {
        public Dictionary<string, GetUnit.Example>? Examples { get; init; }

        public IReadOnlyList<Glossary.Entry?>? Words { get; init; }
    }

    /// <summary>Leaves out questions that nobody could answer, because the right answer is not among the options.</summary>
    public static Result<ArmyNotes> Read(string json)
    {
        try
        {
            var notes = JsonSerializer.Deserialize<Content>(json, Strict) ?? new();
            return new ArmyNotes([.. (notes.Steps ?? []).OfType<Step>().Select(WithoutBrokenAsk)], [.. (notes.Stratagems ?? []).OfType<Stratagem>()])
            {
                Abilities = new Dictionary<string, string>(notes.Abilities ?? [], StringComparer.OrdinalIgnoreCase),
                Examples = new Dictionary<string, GetUnit.Example>(notes.Examples ?? [], StringComparer.OrdinalIgnoreCase),
                Words = [.. (notes.Words ?? []).OfType<Glossary.Entry>()],
            };
        }
        catch (JsonException e)
        {
            return new Error(ErrorKind.Unreadable, $"army-notes, line {e.LineNumber + 1}", e.Message);
        }
    }

    private static Step WithoutBrokenAsk(Step step) =>
        step.Ask is { } ask && !ask.Options.Contains(ask.Answer) ? step with { Ask = null } : step;
}
