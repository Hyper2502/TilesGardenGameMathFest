#nullable enable

using TilesGarden.Application.DTOs;

namespace TilesGarden.Application.Interfaces;

/// <summary>Teacher/Admin authentication service contract with brute-force lockout protection.</summary>
public interface IAdminAuthService
{
    bool IsAuthenticated { get; }
    AuthResult Authenticate(string candidatePassword);
    bool ValidateSessionToken(string? token);
    void Logout();
}
