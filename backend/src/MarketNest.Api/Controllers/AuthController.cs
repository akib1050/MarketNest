using MarketNest.Application.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace MarketNest.Api.Controllers;

[ApiController]
[Route("api/auth")]
[EnableRateLimiting(RateLimits.Auth)]
public class AuthController(IAuthService auth) : ControllerBase
{
    private const string RefreshCookie = "mn_refresh";

    [HttpPost("register")]
    public async Task<AuthResponse> Register(RegisterRequest request, CancellationToken ct) =>
        Complete(await auth.RegisterAsync(request, ct));

    [HttpPost("login")]
    public async Task<AuthResponse> Login(LoginRequest request, CancellationToken ct) =>
        Complete(await auth.LoginAsync(request, ct));

    /// <summary>Exchanges the refresh cookie for a new access token. Called by the client on load and on 401.</summary>
    [HttpPost("refresh")]
    public async Task<ActionResult<AuthResponse>> Refresh(CancellationToken ct)
    {
        if (!Request.Cookies.TryGetValue(RefreshCookie, out var token) || string.IsNullOrEmpty(token))
            return Unauthorized();
        return Complete(await auth.RefreshAsync(token, ct));
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        if (Request.Cookies.TryGetValue(RefreshCookie, out var token) && !string.IsNullOrEmpty(token))
            await auth.LogoutAsync(token, ct);
        Response.Cookies.Delete(RefreshCookie, CookieOptions(DateTimeOffset.UnixEpoch));
        return NoContent();
    }

    [Authorize]
    [HttpGet("me")]
    public UserDto Me() => new(
        Guid.Parse(User.FindFirst("sub")!.Value),
        User.FindFirst("email")!.Value,
        User.FindFirst("name")!.Value,
        User.FindAll("role").Select(c => c.Value).ToList());

    private AuthResponse Complete(AuthResult result)
    {
        Response.Cookies.Append(RefreshCookie, result.RefreshToken, CookieOptions(result.RefreshExpiresAt));
        return result.Response;
    }

    private CookieOptions CookieOptions(DateTimeOffset expires) => new()
    {
        HttpOnly = true,
        Secure = Request.IsHttps,
        SameSite = SameSiteMode.Strict,
        Path = "/api/auth",
        Expires = expires,
    };
}
