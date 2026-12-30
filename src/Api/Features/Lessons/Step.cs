namespace Api.Features.Lessons;

/// <summary>One number to look at: whose it is, what it is called and what it means in plain words.</summary>
public sealed record Look(string Of, string Label, string Value, string Means)
{
    /// <summary>It belongs to the other side.</summary>
    public bool Enemy { get; init; }
}

/// <summary>One line of a small table. <paramref name="Applies"/> marks the line that counts right now.</summary>
public sealed record Row(string When, string Result, bool Applies = false);

/// <summary>A decision for the player. The answer is computed in code.</summary>
public sealed record Ask(string Text, IReadOnlyList<string> Options, string Answer, string Why);

/// <summary>Dice already rolled by the API. Shown when the player rolls.</summary>
/// <param name="Yours">False when your opponent rolls.</param>
/// <param name="Target">What each die needs, or the total when <paramref name="Together"/> is true.</param>
public sealed record DiceRoll(bool Yours, IReadOnlyList<int> Dice, int Target, string Result)
{
    /// <summary>The dice are added up, as for a charge.</summary>
    public bool Together { get; init; }

    /// <summary>Failed dice that were rolled again.</summary>
    public IReadOnlyList<int> Again { get; init; } = [];
}

/// <summary>
/// One step of a lesson, always in the same order: read, look at the numbers, decide, roll, see what it means.
/// </summary>
public sealed record Step(string Title, string Text, string Rule)
{
    public IReadOnlyList<Look> Look { get; init; } = [];

    public IReadOnlyList<Row> Table { get; init; } = [];

    public Ask? Ask { get; init; }

    public DiceRoll? Roll { get; init; }

    /// <summary>How many models of the target are gone after this step.</summary>
    public int? Fallen { get; init; }

    /// <summary>The coach talking: advice, or a detail worth knowing.</summary>
    public string? Tip { get; init; }
}
