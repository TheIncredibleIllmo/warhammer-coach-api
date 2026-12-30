using Api.Common;
using Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Api.Features.Training;

public sealed record CardMemory(string CardKey, int Box, int Misses, DateTimeOffset DueAt);

public interface ITrainingRepository
{
    /// <summary>Read only. To change the player, use <see cref="ChangePlayerAsync"/>.</summary>
    Task<Result<Player>> GetPlayerAsync(CancellationToken ct);

    /// <summary>
    /// Changes the player and saves, together with any record changed on the way. The player is locked
    /// meanwhile, so overlapping answers and lessons wait for each other and no XP is lost. An error saves nothing.
    /// </summary>
    Task<Result<T>> ChangePlayerAsync<T>(Func<Player, Task<Result<T>>> change, CancellationToken ct);

    /// <summary>Tracked. Creates the record on the first answer. Call it inside <see cref="ChangePlayerAsync"/>.</summary>
    Task<CardRecord> GetRecordAsync(string cardKey, CancellationToken ct);

    Task<IReadOnlyList<CardMemory>> ListMemoriesAsync(CancellationToken ct);
}

public sealed class TrainingRepository(AppDbContext db) : ITrainingRepository
{
    public async Task<Result<Player>> GetPlayerAsync(CancellationToken ct) =>
        await db.Players.AsNoTracking().SingleOrDefaultAsync(p => p.Id == Player.LocalId, ct) is { } player ? player : Player.Missing;

    public Task<Result<T>> ChangePlayerAsync<T>(Func<Player, Task<Result<T>>> change, CancellationToken ct) =>
        db.Database.CreateExecutionStrategy().ExecuteAsync<Result<T>>(async () =>
        {
            db.ChangeTracker.Clear(); // after a lost connection this runs again, from fresh data
            await using var transaction = await db.Database.BeginTransactionAsync(ct);
            var player = await db.Players
                .FromSql($"""SELECT * FROM "Players" WHERE "Id" = {Player.LocalId} FOR UPDATE""")
                .SingleOrDefaultAsync(ct);
            if (player is null) return Player.Missing;

            var result = await change(player);
            if (!result.Get(out _, out _)) return result;

            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return result;
        });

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
}
