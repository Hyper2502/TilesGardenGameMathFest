#nullable enable

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using TilesGarden.Application.DTOs;
using TilesGarden.Application.Interfaces;
using TilesGarden.Domain.Entities;
using TilesGarden.Domain.Exceptions;

namespace TilesGarden.Application.Services;

/// <summary>Application use-case service coordinating profiles, classroom policies, and leaderboard.</summary>
public sealed class ProfileService
{
    private const int DefaultMaxLeaderboard = 10;
    private readonly IProfileRepository _repository;

    public ProfileService(IProfileRepository repository)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
    }

    public Task<IReadOnlyList<PlayerProfile>> GetAllProfilesAsync(CancellationToken ct = default) =>
        _repository.GetAllProfilesAsync(ct);

    public Task<PlayerProfile?> SearchByNameAsync(string name, CancellationToken ct = default)
    {
        string clean = ProfileNameSanitizer.Sanitize(name);
        return string.IsNullOrEmpty(clean)
            ? Task.FromResult<PlayerProfile?>(null)
            : _repository.GetByNameAsync(clean, ct);
    }

    public Task<IReadOnlyList<ArcadeRecord>> GetLeaderboardAsync(int limit = DefaultMaxLeaderboard, CancellationToken ct = default) =>
        _repository.GetTopLeaderboardAsync(Math.Clamp(limit, 1, 50), ct);

    public async Task<OperationResult<PlayerProfile>> CreateProfileAsync(
        string rawName, bool isAdminOverride, CancellationToken ct = default)
    {
        ClassroomPolicy policy = await _repository.GetPolicyAsync(ct);
        IReadOnlyList<PlayerProfile> existing = await _repository.GetAllProfilesAsync(ct);
        if (!isAdminOverride && policy.LockProfileCreation)
            return OperationResult<PlayerProfile>.Fail("El profesor ha bloqueado la creación de nuevos perfiles.");
        if (!isAdminOverride && policy.SingleStudentProfileMode && existing.Count >= 1)
            return OperationResult<PlayerProfile>.Fail("Modo individual activo: solo se permite 1 perfil.");

        string cleanName = ProfileNameSanitizer.Sanitize(rawName);
        if (string.IsNullOrEmpty(cleanName))
            return OperationResult<PlayerProfile>.Fail("Escribe un nombre válido (1 a 16 caracteres).");
        if (await _repository.GetByNameAsync(cleanName, ct) is not null)
            return OperationResult<PlayerProfile>.Fail($"Ya existe el jugador \"{cleanName}\".");

        return await PersistNewProfileAsync(cleanName, isAdminOverride, policy, ct);
    }

    public async Task DeleteProfileAsync(string profileId, bool isAdmin, CancellationToken ct = default)
    {
        if (!isAdmin)
            throw new UnauthorizedDomainAccessException("Teacher authorization is required to delete profiles.");

        IReadOnlyList<PlayerProfile> all = await _repository.GetAllProfilesAsync(ct);
        if (all.Count <= 1)
            throw new ProfilePolicyViolationException("At least one active profile must remain.");

        await _repository.DeleteProfileAsync(profileId, ct);
    }

    public async Task UpdatePolicyAsync(bool lockCreation, bool singleMode, bool isAdmin, CancellationToken ct = default)
    {
        if (!isAdmin)
            throw new UnauthorizedDomainAccessException("Teacher authorization is required to update classroom policies.");

        ClassroomPolicy policy = await _repository.GetPolicyAsync(ct);
        policy.LockProfileCreation = lockCreation;
        policy.SingleStudentProfileMode = singleMode;
        policy.UpdatedAtUtc = DateTime.UtcNow;
        await _repository.SavePolicyAsync(policy, ct);
    }

    private async Task<OperationResult<PlayerProfile>> PersistNewProfileAsync(
        string cleanName, bool isAdminOverride, ClassroomPolicy policy, CancellationToken ct)
    {
        DateTime now = DateTime.UtcNow;
        PlayerProfile created = new()
        {
            Id = $"p_{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}_{Guid.NewGuid().ToString("N")[..4]}",
            Name = cleanName,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
            OriginSource = isAdminOverride ? "Profesor/Local" : "Local"
        };

        await _repository.AddProfileAsync(created, ct);
        policy.ActiveProfileId = created.Id;
        policy.UpdatedAtUtc = now;
        await _repository.SavePolicyAsync(policy, ct);
        return OperationResult<PlayerProfile>.Ok(created);
    }
}
