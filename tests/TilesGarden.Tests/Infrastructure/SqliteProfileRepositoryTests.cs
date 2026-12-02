#nullable enable

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TilesGarden.Domain.Entities;
using TilesGarden.Infrastructure.Persistence;
using Xunit;

namespace TilesGarden.Tests.Infrastructure;

public sealed class SqliteProfileRepositoryTests
{
    private static (SqliteConnection Conn, TilesGardenDbContext Db) CreateInMemoryDb()
    {
        SqliteConnection conn = new("DataSource=:memory:");
        conn.Open();
        DbContextOptions<TilesGardenDbContext> options = new DbContextOptionsBuilder<TilesGardenDbContext>()
            .UseSqlite(conn)
            .Options;
        TilesGardenDbContext db = new(options);
        db.Database.EnsureCreated();
        return (conn, db);
    }

    [Fact]
    public async Task AddAndGetProfile_PersistsAndQueriesViaParameterizedLinq()
    {
        var (conn, db) = CreateInMemoryDb();
        await using var _ = conn;
        await using var __ = db;
        SqliteProfileRepository repo = new(db);

        PlayerProfile profile = new() { Id = "p_test_1", Name = "Kiwi" };
        await repo.AddProfileAsync(profile);
        PlayerProfile? found = await repo.GetByNameAsync("kiwi");

        Assert.NotNull(found);
        Assert.Equal("p_test_1", found!.Id);
    }

    [Fact]
    public async Task GetByNameAsync_WithSqlInjectionPayload_DoesNotBypassFilterOrCorruptTable()
    {
        var (conn, db) = CreateInMemoryDb();
        await using var _ = conn;
        await using var __ = db;
        SqliteProfileRepository repo = new(db);

        await repo.AddProfileAsync(new PlayerProfile { Id = "p_safe", Name = "Estudiante" });
        PlayerProfile? sqliAttempt1 = await repo.GetByNameAsync("' OR 1=1 --");
        PlayerProfile? sqliAttempt2 = await repo.GetByNameAsync("x'); DROP TABLE PlayerProfiles;--");
        IReadOnlyList<PlayerProfile> remaining = await repo.GetAllProfilesAsync();

        Assert.Null(sqliAttempt1);
        Assert.Null(sqliAttempt2);
        Assert.Single(remaining);
    }

    [Fact]
    public async Task UpsertArcadeRecord_OrdersTopLeaderboardByStreakDescending()
    {
        var (conn, db) = CreateInMemoryDb();
        await using var _ = conn;
        await using var __ = db;
        SqliteProfileRepository repo = new(db);

        await repo.UpsertArcadeRecordAsync(new ArcadeRecord { ProfileId = "p1", PlayerName = "Ana", Streak = 4, MaxLevel = 5 });
        await repo.UpsertArcadeRecordAsync(new ArcadeRecord { ProfileId = "p2", PlayerName = "Luis", Streak = 9, MaxLevel = 10 });
        IReadOnlyList<ArcadeRecord> top = await repo.GetTopLeaderboardAsync(10);

        Assert.Equal(2, top.Count);
        Assert.Equal("Luis", top[0].PlayerName);
        Assert.Equal(9, top[0].Streak);
    }
}
