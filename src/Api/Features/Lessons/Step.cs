using System.Text.Json.Serialization;

namespace Api.Features.Lessons;

/// <summary>The table seen from above, or from the side for height. The app draws them, and none of them is official art.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<Picture>))]
public enum Picture
{
    /// <summary>Both deployment zones and the objectives between them.</summary>
    Deployment,

    /// <summary>Models of one unit close together, and one too far away.</summary>
    Coherency,

    /// <summary>The ring around a model in which it fights.</summary>
    Engagement,

    /// <summary>What counts as holding an objective.</summary>
    Objective,

    /// <summary>One target in the open, one behind a ruin.</summary>
    Cover,

    /// <summary>Two models that cannot see each other, because a ruin lies between them.</summary>
    Sight,

    /// <summary>A model in a ruin that did not shoot: only enemies within the ring see it.</summary>
    Hidden,

    /// <summary>A wall of a ruin: infantry walks through, a vehicle drives around.</summary>
    Walls,

    /// <summary>The distance of a charge and the two dice that must reach it.</summary>
    Charge,

    /// <summary>How far an enemy reaches in one turn: its move and then a charge.</summary>
    Threat,

    /// <summary>The ring around every enemy in which a unit from reserve may not land.</summary>
    Arrival,

    /// <summary>The small step toward the enemy before the fight.</summary>
    PileIn,
}

/// <summary>One number to look at: whose it is, what it is called and what it means in plain words.</summary>
public sealed record Look(string Of, string Label, string Value, string Means)
{
    /// <summary>It belongs to the other side.</summary>
    public bool Enemy { get; init; }
}

/// <summary>One line of a small table. <paramref name="Applies"/> marks the line that counts right now.</summary>
public sealed record Row(string When, string Result, bool Applies = false);

/// <summary>A decision for the player. The answer is computed in code.</summary>
public sealed record Ask(string Text, IReadOnlyList<string> Options, string Answer, string Why)
{
    /// <summary>How to work it out, on request. It never gives the answer away.</summary>
    public string? Help { get; init; }
}

/// <summary>Dice already rolled by the API. Shown when the player rolls.</summary>
/// <param name="Yours">False when your opponent rolls.</param>
/// <param name="Target">What each die needs, or the total when <see cref="Together"/> is true. Null when there is nothing to reach.</param>
public sealed record DiceRoll(bool Yours, IReadOnlyList<int> Dice, int? Target, string Result)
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

    /// <summary>How many models of the player's last unit on stage are gone after this step. Only in the lesson that plays a whole turn.</summary>
    public int? Lost { get; init; }

    /// <summary>One of our own drawings of the table, by name. The app knows how to draw it.</summary>
    public Picture? Picture { get; init; }

    /// <summary>Where everybody stands after this step. Only in the lesson that plays a whole turn.</summary>
    public Strip? Strip { get; init; }

    /// <summary>What the strip shows until the player has answered and rolled: the places before this step, and the distance it is about. Null when there is nothing to answer or roll.</summary>
    public Strip? StripBefore { get; init; }

    /// <summary>The coach talking: advice, or a detail worth knowing.</summary>
    public string? Tip { get; init; }
}
