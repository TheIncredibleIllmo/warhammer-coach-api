using Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Api.Features.Training;

public sealed record CardMemory(string CardKey, int Box, int Misses, DateTimeOffset DueAt);

public interface ITrainingRepository
{
    /// <summary>Tracked: the caller changes it and then saves.</summary>
    Task<Player> GetPlayerAsync(CancellationToken ct);

    /// <summary>Tracked. Creates the record on the first answer.</summary>
    Task<CardRecord> GetRecordAsync(string cardKey, CancellationToken ct);

    Task<IReadOnlyList<CardMemory>> ListMemoriesAsync(CancellationToken ct);

    Task SaveChangesAsync(CancellationToken ct);
}

public sealed class TrainingRepository(AppDbContext db) : ITrainingRepository
{
    public Task<Player> GetPlayerAsync(CancellationToken ct) =>
        db.Players.SingleAsync(p => p.Id == Player.LocalId, ct);

    public async Task<CardRecord> GetRecordAsync(string cardKey, CancellationToken ct)
    {
        var record = await db.CardRecords.FindAsync([Player.LocalId, cardKey], ct);
        if (record is not null) return record;

        record = new CardRecord { PlayerId = Player.LocalId, CardKey = cardKey };
        db.CardRecords.Add(record);
        return record;
    }

    public async Task<IReadOnlyList<CardMemory>> ListMemoriesAsync(CancellationToken ct) =>
        await db.CardRecords
            .Where(r => r.PlayerId == Player.LocalId)
            .Select(r => new CardMemory(r.CardKey, r.Box, r.Misses, r.DueAt))
            .ToListAsync(ct);

    public Task SaveChangesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
