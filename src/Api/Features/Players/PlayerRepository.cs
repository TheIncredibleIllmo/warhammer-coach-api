using Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Api.Features.Players;

public interface IPlayerRepository
{
    Task<GetPlayer.Response> GetAsync(CancellationToken ct);

    Task SaveAsync(SavePlayer.Request request, CancellationToken ct);
}

public sealed class PlayerRepository(AppDbContext db) : IPlayerRepository
{
    public Task<GetPlayer.Response> GetAsync(CancellationToken ct) =>
        db.Players
            .Where(p => p.Id == Player.LocalId)
            .Select(p => new GetPlayer.Response(p.Callsign, p.Faction, p.CardsPerSession))
            .SingleAsync(ct);

    public Task SaveAsync(SavePlayer.Request request, CancellationToken ct) =>
        db.Players
            .Where(p => p.Id == Player.LocalId)
            .ExecuteUpdateAsync(
                set => set
                    .SetProperty(p => p.Callsign, request.Callsign)
                    .SetProperty(p => p.Faction, request.Faction)
                    .SetProperty(p => p.CardsPerSession, request.CardsPerSession),
                ct);
}
