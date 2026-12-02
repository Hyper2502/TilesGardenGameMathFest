#nullable enable

using Microsoft.EntityFrameworkCore;
using TilesGarden.Domain.Entities;

namespace TilesGarden.Infrastructure.Persistence;

/// <summary>EF Core 8 Code-First DbContext for SQLite persistence.</summary>
public sealed class TilesGardenDbContext : DbContext
{
    public DbSet<PlayerProfile> PlayerProfiles => Set<PlayerProfile>();
    public DbSet<ArcadeRecord> ArcadeRecords => Set<ArcadeRecord>();
    public DbSet<ClassroomPolicy> ClassroomPolicies => Set<ClassroomPolicy>();

    public TilesGardenDbContext(DbContextOptions<TilesGardenDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ConfigureProfiles(modelBuilder);
        ConfigureArcadeRecords(modelBuilder);
        ConfigureClassroomPolicies(modelBuilder);
    }

    private static void ConfigureProfiles(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PlayerProfile>(entity =>
        {
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Id).HasMaxLength(64).IsRequired();
            entity.Property(p => p.Name).HasMaxLength(PlayerProfile.MaxNameLength).IsRequired();
            entity.Property(p => p.OriginSource).HasMaxLength(32).IsRequired();
            entity.Property(p => p.CreatedByExternalId).HasMaxLength(128);
            entity.Property(p => p.CreatedByExternalName).HasMaxLength(128);
            entity.HasIndex(p => p.Name).IsUnique();
        });
    }

    private static void ConfigureArcadeRecords(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ArcadeRecord>(entity =>
        {
            entity.HasKey(r => r.Id);
            entity.Property(r => r.ProfileId).HasMaxLength(64).IsRequired();
            entity.Property(r => r.PlayerName).HasMaxLength(PlayerProfile.MaxNameLength).IsRequired();
            entity.HasIndex(r => r.ProfileId).IsUnique();
        });
    }

    private static void ConfigureClassroomPolicies(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ClassroomPolicy>(entity =>
        {
            entity.HasKey(c => c.Id);
            entity.Property(c => c.ActiveProfileId).HasMaxLength(64).IsRequired();
        });
    }
}
