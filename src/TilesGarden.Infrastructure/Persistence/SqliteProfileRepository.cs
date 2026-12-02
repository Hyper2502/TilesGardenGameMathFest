#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using TilesGarden.Application.Interfaces;
using TilesGarden.Domain.Entities;
using TilesGarden.Domain.Exceptions;

namespace TilesGarden.Infrastructure.Persistence;

/// <summary>
/// GoF Repository implementation backed by EF Core 8 + SQLite.
/// Uses exclusively parameterized LINQ queries (zero raw SQL strings).
/// </summary>
public sealed class SqliteProfileRepository : IProfileRepository
{
    private readonly TilesGardenDbContext _db;

    public SqliteProfileRepository(TilesGardenDbContext db)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
    }

    public Task<PlayerProfile?> GetByIdAsync(string profileId, CancellationToken ct = default)
    {
        string key = profileId.Trim();
        return _db.PlayerProfiles.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == key, ct);
    }

    public Task<PlayerProfile?> GetByNameAsync(string name, CancellationToken ct = default)
    {
        string normalized = name.Trim().ToLowerInvariant();
        return _db.PlayerProfiles.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Name.ToLower() == normalized, ct);
    }

    public async Task<IReadOnlyList<PlayerProfile>> GetAllProfilesAsync(CancellationToken ct = default) =>
        await _db.PlayerProfiles.AsNoTracking()
            .OrderBy(p => p.CreatedAtUtc)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<ArcadeRecord>> GetTopLeaderboardAsync(int maxEntries, CancellationToken ct = default) =>
        await _db.ArcadeRecords.AsNoTracking()
            .Where(r => r.Streak > 0)
            .OrderByDescending(r => r.Streak)
            .ThenByDescending(r => r.MaxLevel)
            .ThenBy(r => r.AchievedAtUtc)
            .Take(Math.Clamp(maxEntries, 1, 50))
            .ToListAsync(ct);

    public async Task<ClassroomPolicy> GetPolicyAsync(CancellationToken ct = default)
    {
        ClassroomPolicy? policy = await _db.ClassroomPolicies.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == 1, ct);

        if (policy is not null)
            return policy;

        ClassroomPolicy created = new() { Id = 1, ActiveProfileId = "default_p1", UpdatedAtUtc = DateTime.UtcNow };
        _db.ClassroomPolicies.Add(created);
        await _db.SaveChangesAsync(ct);
        return created;
    }

    public async Task AddProfileAsync(PlayerProfile profile, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(profile);
        _db.PlayerProfiles.Add(profile);
        await _db.SaveChangesAsync(ct);
    }

    public async Task UpdateProfileAsync(PlayerProfile profile, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(profile);
        PlayerProfile? tracked = await _db.PlayerProfiles.FirstOrDefaultAsync(p => p.Id == profile.Id, ct);
        if (tracked is null)
            throw new EntityNotFoundDomainException(nameof(PlayerProfile), profile.Id);

        _db.Entry(tracked).CurrentValues.SetValues(profile);
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteProfileAsync(string profileId, CancellationToken ct = default)
    {
        PlayerProfile? target = await _db.PlayerProfiles.FirstOrDefaultAsync(p => p.Id == profileId, ct);
        if (target is null)
            throw new EntityNotFoundDomainException(nameof(PlayerProfile), profileId);

        List<ArcadeRecord> records = await _db.ArcadeRecords
            .Where(r => r.ProfileId == profileId)
            .ToListAsync(ct);

        _db.ArcadeRecords.RemoveRange(records);
        _db.PlayerProfiles.Remove(target);
        await _db.SaveChangesAsync(ct);
    }

    public async Task UpsertArcadeRecordAsync(ArcadeRecord record, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(record);
        if (record.Streak <= 0)
            return;

        ArcadeRecord? existing = await _db.ArcadeRecords
            .FirstOrDefaultAsync(r => r.ProfileId == record.ProfileId, ct);

        if (existing is null)
            _db.ArcadeRecords.Add(record);
        else
            UpdateRecordIfImproved(existing, record);

        await _db.SaveChangesAsync(ct);
    }

    public async Task ClearLeaderboardAsync(CancellationToken ct = default)
    {
        List<ArcadeRecord> all = await _db.ArcadeRecords.ToListAsync(ct);
        _db.ArcadeRecords.RemoveRange(all);
        await _db.SaveChangesAsync(ct);
    }

    public async Task SavePolicyAsync(ClassroomPolicy policy, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(policy);
        ClassroomPolicy? existing = await _db.ClassroomPolicies.FirstOrDefaultAsync(c => c.Id == 1, ct);
        if (existing is null)
            _db.ClassroomPolicies.Add(policy);
        else
            _db.Entry(existing).CurrentValues.SetValues(policy);

        await _db.SaveChangesAsync(ct);
    }

    private static void UpdateRecordIfImproved(ArcadeRecord existing, ArcadeRecord incoming)
    {
        existing.PlayerName = incoming.PlayerName;
        bool improved = incoming.Streak > existing.Streak ||
                        (incoming.Streak == existing.Streak && incoming.MaxLevel > existing.MaxLevel);
        if (!improved)
            return;

        existing.Streak = incoming.Streak;
        existing.MaxLevel = incoming.MaxLevel;
        existing.AchievedAtUtc = incoming.AchievedAtUtc;
    }
}
