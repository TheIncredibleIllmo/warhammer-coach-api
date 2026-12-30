using Api.Common;
using Api.Data;
using Api.Features.Training;
using Microsoft.EntityFrameworkCore;

namespace Api.Features.Lessons;

/// <summary>Remembers where the player stopped in each lesson.</summary>
public interface ILessonRepository
{
    Task<IReadOnlyList<LessonPlace>> ListPlacesAsync(CancellationToken ct);

    /// <summary>Replaces the earlier place in the same lesson.</summary>
    Task<Result<Done>> SavePlaceAsync(LessonPlace place, CancellationToken ct);

    /// <summary>Also fine when there is none.</summary>
    Task<Result<Done>> ForgetPlaceAsync(string lessonId, CancellationToken ct);
}

public sealed class LessonRepository(AppDbContext db, ITrainingRepository training) : ILessonRepository
{
    public async Task<IReadOnlyList<LessonPlace>> ListPlacesAsync(CancellationToken ct) =>
        await db.LessonPlaces.AsNoTracking().Where(p => p.PlayerId == Player.LocalId).ToListAsync(ct);

    public Task<Result<Done>> SavePlaceAsync(LessonPlace place, CancellationToken ct) =>
        training.ChangePlayerAsync<Done>(async _ =>
        {
            place.PlayerId = Player.LocalId;
            var existing = await db.LessonPlaces.SingleOrDefaultAsync(
                p => p.PlayerId == Player.LocalId && p.LessonId == place.LessonId, ct);
            if (existing is null) db.LessonPlaces.Add(place);
            else db.Entry(existing).CurrentValues.SetValues(place);
            return new Done();
        }, ct);

    public async Task<Result<Done>> ForgetPlaceAsync(string lessonId, CancellationToken ct)
    {
        await db.LessonPlaces.Where(p => p.PlayerId == Player.LocalId && p.LessonId == lessonId).ExecuteDeleteAsync(ct);
        return new Done();
    }
}
