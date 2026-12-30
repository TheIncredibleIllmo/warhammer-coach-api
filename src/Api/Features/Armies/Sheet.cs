namespace Api.Features.Armies;

/// <summary>What a datasheet says besides its numbers, in the words of the owner's codex. Read from this computer, never kept.</summary>
/// <param name="Weapons">Every weapon the unit could carry.</param>
public sealed record Sheet(IReadOnlyList<Weapon> Weapons)
{
    public static readonly Sheet Empty = new([]);

    public IReadOnlyList<SheetAbility> Abilities { get; init; } = [];

    /// <summary>Core abilities, such as "Deep Strike" or "Deadly Demise D3".</summary>
    public IReadOnlyList<string> Core { get; init; } = [];

    /// <summary>Which weapons can be swapped, one rule per line.</summary>
    public IReadOnlyList<string> Swaps { get; init; } = [];
}

public sealed record SheetAbility(string Name, string Text);
