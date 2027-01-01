using Api.Features.Armies;

namespace Api.Features.Opponents;

/// <summary>An army to play against. Its units are never part of the player's own army.</summary>
/// <param name="Id">The folder in the library: <c>orks</c>.</param>
public sealed record Opponent(string Id, string Name, IReadOnlyList<Unit> Units)
{
    /// <summary>False for the invented practice opponent.</summary>
    public bool IsReal { get; init; } = true;

    public required string Plays { get; init; }

    /// <summary>Names a unit across armies, because two armies may have a unit with the same name.</summary>
    public string TargetId(Unit unit) => $"{Id}:{unit.Id}";
}
