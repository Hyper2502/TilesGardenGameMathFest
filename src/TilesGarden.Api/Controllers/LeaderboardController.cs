#nullable enable

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using TilesGarden.Application.Interfaces;
using TilesGarden.Application.Services;
using TilesGarden.Domain.Entities;
using TilesGarden.Domain.Exceptions;

namespace TilesGarden.Api.Controllers;

[ApiController]
[Route("api/leaderboard")]
public sealed class LeaderboardController : ControllerBase
{
    private const string AdminHeader = "X-Admin-Session";
    private readonly ProfileService _profileService;
    private readonly IProfileRepository _repository;
    private readonly IAdminAuthService _authService;

    public LeaderboardController(
        ProfileService profileService,
        IProfileRepository repository,
        IAdminAuthService authService)
    {
        _profileService = profileService;
        _repository = repository;
        _authService = authService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ArcadeRecord>>> GetTop([FromQuery] int limit = 10, CancellationToken ct = default) =>
        Ok(await _profileService.GetLeaderboardAsync(limit, ct));

    [HttpDelete]
    public async Task<IActionResult> Clear(CancellationToken ct)
    {
        if (!Request.Headers.TryGetValue(AdminHeader, out var token) || !_authService.ValidateSessionToken(token.ToString()))
            throw new UnauthorizedDomainAccessException("Teacher authorization is required to clear leaderboard.");

        await _repository.ClearLeaderboardAsync(ct);
        return NoContent();
    }
}
