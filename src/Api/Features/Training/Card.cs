namespace Api.Features.Training;

/// <param name="Of">Whose number it is, for example a unit of the player's army with exactly this number.</param>
/// <param name="Kind">The silhouette that goes with <paramref name="Of"/>.</param>
public sealed record Fact(string Label, string Value, string? Of = null, string? Kind = null);

/// <summary>
/// One question. The answer is always computed or written in code, never by a language model.
/// <paramref name="Rule"/> is a section number to look up in your own rulebook.
/// </summary>
public sealed record Card(
    string Key, string Skill, string Question, IReadOnlyList<Fact> Facts,
    IReadOnlyList<string> Options, string Answer, string Why, string Rule);
