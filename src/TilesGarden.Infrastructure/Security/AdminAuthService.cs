#nullable enable

using System;
using System.Security.Cryptography;
using TilesGarden.Application.DTOs;
using TilesGarden.Application.Interfaces;

namespace TilesGarden.Infrastructure.Security;

/// <summary>
/// Teacher/Admin authentication service backed by BCrypt with brute-force lockout protection.
/// Never accepts client-supplied hash overrides (patches SEC-01, SEC-02, SEC-05).
/// </summary>
public sealed class AdminAuthService : IAdminAuthService
{
    public const string EnvHashVariable = "TILES_GARDEN_ADMIN_BCRYPT_HASH";
    public const string EnvInitPasswordVariable = "TILES_GARDEN_INIT_ADMIN_PASSWORD";
    private const int MaxFailedAttempts = 5;
    private static readonly TimeSpan LockoutDuration = TimeSpan.FromSeconds(60);

    private readonly IPasswordHasher _hasher;
    private readonly Func<DateTime> _utcNow;
    private readonly Lazy<string> _configuredHash;
    private int _failedAttempts;
    private DateTime? _lockoutUntilUtc;
    private string? _activeSessionToken;

    public bool IsAuthenticated => !string.IsNullOrEmpty(_activeSessionToken);

    public AdminAuthService(
        IPasswordHasher hasher,
        string? explicitBcryptHash = null,
        Func<DateTime>? utcNowProvider = null)
    {
        _hasher = hasher ?? throw new ArgumentNullException(nameof(hasher));
        _utcNow = utcNowProvider ?? (() => DateTime.UtcNow);
        _configuredHash = new Lazy<string>(() => ResolveTargetHash(explicitBcryptHash));
    }

    public AuthResult Authenticate(string candidatePassword)
    {
        if (TryGetRemainingLockout(out int remainingSeconds))
            return new AuthResult(false, true, remainingSeconds, $"Bloqueado temporalmente ({remainingSeconds}s).");

        if (string.IsNullOrEmpty(candidatePassword))
            return RegisterFailedAttempt();

        if (!_hasher.VerifyPassword(candidatePassword, _configuredHash.Value))
            return RegisterFailedAttempt();

        _failedAttempts = 0;
        _lockoutUntilUtc = null;
        _activeSessionToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        return new AuthResult(true, false, 0, "Autenticación docente verificada.", _activeSessionToken);
    }

    public bool ValidateSessionToken(string? token)
    {
        if (string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(_activeSessionToken))
            return false;

        byte[] supplied = System.Text.Encoding.UTF8.GetBytes(token.Trim());
        byte[] expected = System.Text.Encoding.UTF8.GetBytes(_activeSessionToken);
        return supplied.Length == expected.Length && CryptographicOperations.FixedTimeEquals(supplied, expected);
    }

    public void Logout()
    {
        _activeSessionToken = null;
    }

    private string ResolveTargetHash(string? explicitHash)
    {
        if (!string.IsNullOrWhiteSpace(explicitHash))
            return explicitHash.Trim();

        string? envHash = Environment.GetEnvironmentVariable(EnvHashVariable);
        if (!string.IsNullOrWhiteSpace(envHash))
            return envHash.Trim();

        string devSeed = Environment.GetEnvironmentVariable(EnvInitPasswordVariable) ?? "KeiserMath2026Admin!$";
        return _hasher.HashPassword(devSeed);
    }

    private bool TryGetRemainingLockout(out int remainingSeconds)
    {
        if (_lockoutUntilUtc is null)
        {
            remainingSeconds = 0;
            return false;
        }

        TimeSpan diff = _lockoutUntilUtc.Value - _utcNow();
        if (diff <= TimeSpan.Zero)
        {
            _lockoutUntilUtc = null;
            _failedAttempts = 0;
            remainingSeconds = 0;
            return false;
        }

        remainingSeconds = Math.Max(1, (int)Math.Ceiling(diff.TotalSeconds));
        return true;
    }

    private AuthResult RegisterFailedAttempt()
    {
        _failedAttempts++;
        if (_failedAttempts >= MaxFailedAttempts)
        {
            _lockoutUntilUtc = _utcNow().Add(LockoutDuration);
            int secs = (int)LockoutDuration.TotalSeconds;
            return new AuthResult(false, true, secs, $"Demasiados intentos fallidos. Espera {secs}s.");
        }

        return new AuthResult(false, false, 0, "Contraseña incorrecta.");
    }
}
