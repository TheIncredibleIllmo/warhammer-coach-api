namespace Api.Features.Training.Decks;

/// <summary>A judgement call, written in our own words. Never paste rulebook text here.</summary>
public sealed record Call(
    string Id, string Situation, string Question, IReadOnlyList<string> Options, string Answer, string Why, string Rule)
{
    public static string Yes => T("Yes", "Sí");
    public static string No => "No";

    public static IReadOnlyList<string> YesNo => [Yes, No];

    public Card ToCard(string skill) =>
        new($"{skill}-{Id}", skill, Question, [new(T("Situation", "Situación"), Situation)], Options, Answer, Why, Rule);
}
