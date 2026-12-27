using MarketNest.Application;
using Microsoft.AspNetCore.Identity;

namespace MarketNest.Infrastructure.Identity;

public class AppUser : IdentityUser<Guid>
{
    public string FullName { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>Only the SHA-256 of the token is stored, so a database leak does not leak sessions.</summary>
public class RefreshToken
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public AppUser User { get; set; } = null!;
    public string TokenHash { get; set; } = "";
    public DateTime ExpiresAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    public bool IsActive => RevokedAt is null && ExpiresAt > DateTime.UtcNow;
}

public class JwtOptions
{
    public const string Section = "Jwt";
    public string Key { get; set; } = "";
    public string Issuer { get; set; } = "MarketNest";
    public string Audience { get; set; } = "MarketNest";
    public int AccessTokenMinutes { get; set; } = 15;
    public int RefreshTokenDays { get; set; } = 14;
}

/// <summary>Stand-in until Stripe is wired up: approves every charge.</summary>
public class FakePaymentGateway : IPaymentGateway
{
    public Task<string> ChargeAsync(string orderNumber, decimal amount, CancellationToken ct = default) =>
        Task.FromResult($"fake_{Guid.NewGuid():N}");

    public Task RefundAsync(string paymentReference, CancellationToken ct = default) => Task.CompletedTask;
}
