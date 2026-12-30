namespace Api.Features.Armies;

/// <summary>What stands in an exported list, also for units we have no datasheet for.</summary>
/// <param name="Limit">The size of the match in points, when the list names it.</param>
public sealed record ArmyList(string Name, int Points, int? Limit)
{
    /// <summary>As printed: "Tacticus Attack Force and Terminator Storm Force". Null when the list names none.</summary>
    public string? Detachments { get; init; }

    public IReadOnlyList<ListedUnit> Units { get; init; } = [];
}

public sealed record ListedUnit(string Name, int Points);
