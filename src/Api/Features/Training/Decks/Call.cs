namespace Api.Features.Training.Decks;

/// <summary>A judgement call, written in our own words. Never paste rulebook text here.</summary>
public sealed record Call(
    string Id, string Situation, string Question, IReadOnlyList<string> Options, string Answer, string Why, string Rule)
{
    public const string Yes = "Yes";
    public const string No = "No";

    public static readonly IReadOnlyList<string> YesNo = [Yes, No];

    public Card ToCard(string skill) =>
        new($"{skill}-{Id}", skill, Question, [new("Situation", Situation)], Options, Answer, Why, Rule);
}
