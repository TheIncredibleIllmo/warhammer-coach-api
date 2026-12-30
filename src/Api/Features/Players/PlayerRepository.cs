using Api.Common;
using Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Api.Features.Players;

public interface IPlayerRepository
{
    Task<Result<GetPlayer.Response>> GetAsync(CancellationToken ct);

    Task<Result<Done>> SaveAsync(SavePlayer.Request request, CancellationToken ct);
}

public sealed class PlayerRepository(AppDbContext db) : IPlayerRepository
{
    public async Task<Result<GetPlayer.Response>> GetAsync(CancellationToken ct) =>
        await db.Players
            .Where(p => p.Id == Player.LocalId)
            .Select(p => new GetPlayer.Response(p.Callsign, p.Faction, p.CardsPerSession))
            .SingleOrDefaultAsync(ct) is { } player ? player : Player.Missing;

    public async Task<Result<Done>> SaveAsync(SavePlayer.Request request, CancellationToken ct) =>
        await db.Players
            .Where(p => p.Id == Player.LocalId)
            .ExecuteUpdateAsync(
                set => set
                    .SetProperty(p => p.Callsign, request.Callsign)
                    .SetProperty(p => p.Faction, request.Faction)
                    .SetProperty(p => p.CardsPerSession, request.CardsPerSession),
                ct) > 0 ? new Done() : Player.Missing;
}
