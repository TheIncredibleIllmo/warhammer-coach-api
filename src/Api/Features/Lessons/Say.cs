namespace Api.Features.Lessons;

/// <summary>Small helpers for plain sentences and answer options.</summary>
public static class Say
{
    public static string Yes => T("Yes", "Sí");
    public static string No => "No";
    public static string You => T("You", "Tú");
    public static string Opponent => T("Your opponent", "Tu rival");
    public static string Nobody => T("Nobody", "Nadie");
    public static string MoveLabel => T("Move (M)", "Movimiento (M)");
    public static string ApLabel => T("Armor Penetration (AP)", "Penetración de Armadura (AP)");

    public static IReadOnlyList<string> YesNo => [Yes, No];

    /// <summary>"1 hit", "3 hits". In Spanish every word changes: "3 heridas mortales".</summary>
    public static string Count(int number, string thing) =>
        number == 1 ? $"1 {thing}"
        : IsSpanish ? $"{number} {string.Join(' ', thing.Split(' ').Select(word => word + ("aeiou".Contains(word[^1]) ? "s" : "es")))}"
        : $"{number} {thing}s";

    /// <summary>The answer among believable neighbours, in order.</summary>
    public static IReadOnlyList<string> Near(int answer, params int[] others) =>
        [.. others.Append(answer).Where(n => n >= 0).Distinct().Order().Select(n => $"{n}")];

    public static string Ap(int ap) => ap == 0 ? "0" : $"-{ap}";

    public static List<int> Throw(int count, Random random) => [.. Enumerable.Range(0, count).Select(_ => random.Next(1, 7))];
}
