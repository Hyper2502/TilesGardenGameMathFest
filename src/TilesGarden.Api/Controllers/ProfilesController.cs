#nullable enable

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using TilesGarden.Application.DTOs;
using TilesGarden.Application.Interfaces;
using TilesGarden.Application.Services;
using TilesGarden.Domain.Entities;

namespace TilesGarden.Api.Controllers;

public sealed record CreateProfileRequest(string Name);
public sealed record UpdatePolicyRequest(bool LockProfileCreation, bool SingleStudentProfileMode);

[ApiController]
[Route("api/profiles")]
public sealed class ProfilesController : ControllerBase
{
    private const string AdminHeader = "X-Admin-Session";
    private readonly ProfileService _profileService;
    private readonly IAdminAuthService _authService;

    public ProfilesController(ProfileService profileService, IAdminAuthService authService)
    {
        _profileService = profileService;
        _authService = authService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PlayerProfile>>> GetAll(CancellationToken ct) =>
        Ok(await _profileService.GetAllProfilesAsync(ct));

    [HttpGet("search")]
    public async Task<ActionResult<PlayerProfile>> Search([FromQuery] string name, CancellationToken ct)
    {
        PlayerProfile? found = await _profileService.SearchByNameAsync(name ?? string.Empty, ct);
        return found is null ? NotFound() : Ok(found);
    }

    [HttpPost]
    public async Task<ActionResult<PlayerProfile>> Create([FromBody] CreateProfileRequest req, CancellationToken ct)
    {
        bool isAdmin = IsAuthorizedAdmin();
        OperationResult<PlayerProfile> res = await _profileService.CreateProfileAsync(req?.Name ?? string.Empty, isAdmin, ct);
        return res.Succeeded && res.Value is not null
            ? CreatedAtAction(nameof(GetAll), new { id = res.Value.Id }, res.Value)
            : BadRequest(new { error = res.ErrorMessage });
    }

    [HttpDelete("{profileId}")]
    public async Task<IActionResult> Delete(string profileId, CancellationToken ct)
    {
        await _profileService.DeleteProfileAsync(profileId, IsAuthorizedAdmin(), ct);
        return NoContent();
    }

    [HttpPut("policy")]
    public async Task<IActionResult> UpdatePolicy([FromBody] UpdatePolicyRequest req, CancellationToken ct)
    {
        await _profileService.UpdatePolicyAsync(req.LockProfileCreation, req.SingleStudentProfileMode, IsAuthorizedAdmin(), ct);
        return NoContent();
    }

    private bool IsAuthorizedAdmin() =>
        Request.Headers.TryGetValue(AdminHeader, out var token) &&
        _authService.ValidateSessionToken(token.ToString());
}
