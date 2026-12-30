namespace Api.Features.Formats;

/// <summary>
/// A match size. Adding 2,000 points or Combat Patrol means switching <see cref="Playable"/> on
/// and adding its cards; nothing else reads a hard-coded points value.
/// </summary>
public sealed record GameFormat(
    string Id, string Name, int Points, int DetachmentPoints, int Rounds, string Table, bool Playable)
{
    public static readonly GameFormat Incursion = new("incursion", "Incursion", 1000, 2, 5, "44\" x 60\"", true);

    public static readonly IReadOnlyList<GameFormat> All =
    [
        // Combat Patrol uses fixed boxes, so it has no points limit. Confirm the rest before enabling it.
        new("combat-patrol", "Combat Patrol", 0, 0, 5, "44\" x 30\"", false),
        Incursion,
        new("strike-force", "Strike Force", 2000, 3, 5, "44\" x 60\"", false),
    ];
}
