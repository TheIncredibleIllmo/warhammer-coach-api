namespace Api.Features.Training;

public sealed record Fact(string Label, string Value);

/// <summary>
/// One question. The answer is always computed or written in code, never by a language model.
/// <paramref name="Rule"/> is a section number to look up in your own rulebook.
/// </summary>
public sealed record Card(
    string Key, string Skill, string Question, IReadOnlyList<Fact> Facts,
    IReadOnlyList<string> Options, string Answer, string Why, string Rule);
