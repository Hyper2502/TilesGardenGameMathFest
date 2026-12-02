#nullable enable

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using TilesGarden.Domain.Entities;

namespace TilesGarden.Application.Interfaces;

/// <summary>
/// GoF Repository Pattern contract. Implementations MUST use EF Core parameterized LINQ exclusively.
/// </summary>
public interface IProfileRepository
{
    Task<PlayerProfile?> GetByIdAsync(string profileId, CancellationToken ct = default);
    Task<PlayerProfile?> GetByNameAsync(string name, CancellationToken ct = default);
    Task<IReadOnlyList<PlayerProfile>> GetAllProfilesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<ArcadeRecord>> GetTopLeaderboardAsync(int maxEntries, CancellationToken ct = default);
    Task<ClassroomPolicy> GetPolicyAsync(CancellationToken ct = default);
    Task AddProfileAsync(PlayerProfile profile, CancellationToken ct = default);
    Task UpdateProfileAsync(PlayerProfile profile, CancellationToken ct = default);
    Task DeleteProfileAsync(string profileId, CancellationToken ct = default);
    Task UpsertArcadeRecordAsync(ArcadeRecord record, CancellationToken ct = default);
    Task ClearLeaderboardAsync(CancellationToken ct = default);
    Task SavePolicyAsync(ClassroomPolicy policy, CancellationToken ct = default);
}
