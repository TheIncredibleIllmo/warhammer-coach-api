using System.Text.Json.Serialization;

namespace Api.Features.Lessons;

/// <summary>What stands on the strip.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<Mark>))]
public enum Mark
{
    /// <summary>The unit that holds the near objective and shoots.</summary>
    Holder,

    /// <summary>The unit that moves up and charges.</summary>
    Fighter,

    Enemy,
    NearObjective,
    MiddleObjective,
}

/// <param name="At">Inches from the left end of the strip, to the edge that faces the other side.</param>
public sealed record Spot(Mark Mark, string Name, int At)
{
    /// <summary>Where it stood before this step. Null when it did not move in it.</summary>
    public int? From { get; init; }

    /// <summary>Nobody of it is left.</summary>
    public bool Gone { get; init; }
}

/// <summary>The distance this step is about, between two marks.</summary>
public sealed record Measure(Mark From, Mark To, int Inches);

/// <summary>
/// The table as one line, from the side of the player to the side of the enemy, in inches.
/// It shows the end of a step: the app keeps the one before until the player has answered and rolled.
/// </summary>
public sealed record Strip(int Length, IReadOnlyList<Spot> Spots)
{
    public Measure? Measure { get; init; }
}
