using System.ComponentModel.DataAnnotations;

namespace MarketNest.Application.Auth;

public record RegisterRequest(
    [Required, EmailAddress] string Email,
    [Required, MinLength(8)] string Password,
    [Required, MaxLength(100)] string FullName);

public record LoginRequest([Required, EmailAddress] string Email, [Required] string Password);

public record UserDto(Guid Id, string Email, string FullName, IReadOnlyList<string> Roles);

public record AuthResponse(string AccessToken, DateTime ExpiresAt, UserDto User);

/// <summary>The refresh token travels separately so the API can put it in an HttpOnly cookie.</summary>
public record AuthResult(AuthResponse Response, string RefreshToken, DateTime RefreshExpiresAt);

public interface IAuthService
{
    Task<AuthResult> RegisterAsync(RegisterRequest request, CancellationToken ct = default);
    Task<AuthResult> LoginAsync(LoginRequest request, CancellationToken ct = default);
    /// <summary>Rotates the refresh token: the presented one is revoked and a new pair is issued.</summary>
    Task<AuthResult> RefreshAsync(string refreshToken, CancellationToken ct = default);
    Task LogoutAsync(string refreshToken, CancellationToken ct = default);
}
