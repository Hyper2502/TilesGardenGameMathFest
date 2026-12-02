#nullable enable

using System;
using TilesGarden.Application.Interfaces;

namespace TilesGarden.Infrastructure.Security;

/// <summary>Adaptive BCrypt password hasher (work factor 11, unique random salt per hash).</summary>
public sealed class BCryptPasswordHasher : IPasswordHasher
{
    private const int WorkFactor = 11;

    public string HashPassword(string plainTextPassword)
    {
        if (string.IsNullOrEmpty(plainTextPassword))
            throw new ArgumentException("Password cannot be empty.", nameof(plainTextPassword));

        return BCrypt.Net.BCrypt.HashPassword(plainTextPassword, workFactor: WorkFactor);
    }

    public bool VerifyPassword(string plainTextPassword, string storedHash)
    {
        if (string.IsNullOrEmpty(plainTextPassword) || string.IsNullOrWhiteSpace(storedHash))
            return false;

        try
        {
            return BCrypt.Net.BCrypt.Verify(plainTextPassword, storedHash);
        }
        catch (BCrypt.Net.SaltParseException)
        {
            return false;
        }
    }
}
