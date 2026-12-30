using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Api.Data;

public sealed class PlayerConfiguration : IEntityTypeConfiguration<Player>
{
    public void Configure(EntityTypeBuilder<Player> builder)
    {
        builder.Property(p => p.Callsign).HasMaxLength(30);
        builder.Property(p => p.Faction).HasMaxLength(40);
        builder.HasData(new Player
        {
            Id = Player.LocalId,
            Callsign = "Recruit",
            Faction = "space-marines",
            CardsPerSession = 10,
        });
    }
}

public sealed class CardRecordConfiguration : IEntityTypeConfiguration<CardRecord>
{
    public void Configure(EntityTypeBuilder<CardRecord> builder)
    {
        builder.HasKey(r => new { r.PlayerId, r.CardKey });
        builder.Property(r => r.CardKey).HasMaxLength(60);
        builder.HasOne<Player>().WithMany().HasForeignKey(r => r.PlayerId);
    }
}
