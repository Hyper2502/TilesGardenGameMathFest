#nullable enable

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using TilesGarden.Application.DTOs;
using TilesGarden.Application.Interfaces;

namespace TilesGarden.Api.Controllers;

public sealed record AdminLoginRequest(string Password);

[ApiController]
[Route("api/admin")]
public sealed class AdminAuthController : ControllerBase
{
    private readonly IAdminAuthService _authService;

    public AdminAuthController(IAdminAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("login")]
    public ActionResult<AuthResult> Login([FromBody] AdminLoginRequest request)
    {
        AuthResult result = _authService.Authenticate(request?.Password ?? string.Empty);
        if (result.IsLockedOut)
            return StatusCode(StatusCodes.Status429TooManyRequests, result);
        if (!result.Succeeded)
            return Unauthorized(result);

        return Ok(result);
    }

    [HttpPost("logout")]
    public IActionResult Logout()
    {
        _authService.Logout();
        return NoContent();
    }
}
