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

public sealed class LessonPlaceConfiguration : IEntityTypeConfiguration<LessonPlace>
{
    public void Configure(EntityTypeBuilder<LessonPlace> builder)
    {
        builder.HasKey(p => new { p.PlayerId, p.LessonId });
        builder.Property(p => p.LessonId).HasMaxLength(40);
        builder.Property(p => p.Unit).HasMaxLength(100);
        builder.Property(p => p.Weapon).HasMaxLength(100);
        builder.Property(p => p.Target).HasMaxLength(100);
        builder.HasOne<Player>().WithMany().HasForeignKey(p => p.PlayerId);
    }
}

public sealed class SavedListConfiguration : IEntityTypeConfiguration<SavedList>
{
    public void Configure(EntityTypeBuilder<SavedList> builder)
    {
        builder.HasKey(l => l.PlayerId);
        builder.Property(l => l.PlayerId).ValueGeneratedNever();
        builder.Property(l => l.Text).HasMaxLength(Api.Features.Armies.SaveArmyList.Longest);
        builder.HasOne<Player>().WithOne().HasForeignKey<SavedList>(l => l.PlayerId);
    }
}
