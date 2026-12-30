using System.Text.Json;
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

    /// <summary>Leaves out questions that nobody could answer, because the right answer is not among the options.</summary>
    public static ArmyNotes Read(string json)
    {
        var notes = JsonSerializer.Deserialize<ArmyNotes>(json, JsonSerializerOptions.Web) ?? None;
        return new([.. (notes.Steps ?? []).Select(WithoutBrokenAsk)], notes.Stratagems ?? []);
    }

    private static Step WithoutBrokenAsk(Step step) =>
        step.Ask is { } ask && !ask.Options.Contains(ask.Answer) ? step with { Ask = null } : step;
}
