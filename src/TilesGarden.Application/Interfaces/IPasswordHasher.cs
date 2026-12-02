#nullable enable

namespace TilesGarden.Application.Interfaces;

/// <summary>Cryptographic password hashing contract (implemented via BCrypt).</summary>
public interface IPasswordHasher
{
    string HashPassword(string plainTextPassword);
    bool VerifyPassword(string plainTextPassword, string storedHash);
}
