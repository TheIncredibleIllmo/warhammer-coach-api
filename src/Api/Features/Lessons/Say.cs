namespace Api.Features.Lessons;

/// <summary>Small helpers for plain sentences and answer options.</summary>
public static class Say
{
    public const string Yes = "Yes";
    public const string No = "No";
    public const string You = "You";
    public const string Opponent = "Your opponent";

    public static readonly IReadOnlyList<string> YesNo = [Yes, No];

    /// <summary>"1 hit", "3 hits".</summary>
    public static string Count(int number, string thing) => $"{number} {thing}{(number == 1 || thing.EndsWith('s') ? "" : "s")}";

    /// <summary>The answer among believable neighbours, in order.</summary>
    public static IReadOnlyList<string> Near(int answer, params int[] others) =>
        [.. others.Append(answer).Where(n => n >= 0).Distinct().Order().Select(n => $"{n}")];

    public static string Ap(int ap) => ap == 0 ? "0" : $"-{ap}";

    public static List<int> Throw(int count, Random random) => [.. Enumerable.Range(0, count).Select(_ => random.Next(1, 7))];
}
