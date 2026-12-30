namespace Api.Data;

/// <summary>What one player remembers about one card. Boxes follow the Leitner system.</summary>
public sealed class CardRecord
{
    public const int TopBox = 5;

    private static readonly TimeSpan[] Waits =
    [
        TimeSpan.Zero,
        TimeSpan.FromMinutes(10),
        TimeSpan.FromDays(1),
        TimeSpan.FromDays(3),
        TimeSpan.FromDays(7),
        TimeSpan.FromDays(21),
    ];

    public int PlayerId { get; set; }
    public required string CardKey { get; set; }
    public int Box { get; set; }
    public int Attempts { get; set; }
    public int Misses { get; set; }
    public DateTimeOffset DueAt { get; set; }

    public void Answer(bool correct, DateTimeOffset now)
    {
        Attempts++;
        Misses += correct ? 0 : 1;
        Box = correct ? Math.Min(Box + 1, TopBox) : 0;
        DueAt = now + Waits[Box];
    }
}
