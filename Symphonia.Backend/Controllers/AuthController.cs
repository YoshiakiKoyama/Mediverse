using Microsoft.AspNetCore.Mvc;
using Symphonia.Backend.DTOs;
using Symphonia.Backend.Services;

namespace Symphonia.Backend.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly AuthService _authService;

    public AuthController(AuthService authService)
    {
        _authService = authService;
    }

    /// <summary>Creates an account. The client signs in separately to obtain a token.</summary>
    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        var success = await _authService.RegisterAsync(request);

        if (!success)
        {
            return Conflict(new { message = "Username or email already exists." });
        }

        return Ok(new { message = "Registration successful." });
    }

    /// <summary>Exchanges a username and password for a bearer token.</summary>
    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request)
    {
        var response = await _authService.LoginAsync(request);
        // Use the same error for an unknown account and an incorrect password.
        if (response is null)
            return Unauthorized(new { message = "Invalid username or password." });

        return Ok(response);
    }
}
