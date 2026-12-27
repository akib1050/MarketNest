using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using MarketNest.Application;
using MarketNest.Application.Auth;
using MarketNest.Domain;
using MarketNest.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace MarketNest.Infrastructure.Identity;

public class AuthService(UserManager<AppUser> users, AppDbContext db, IOptions<JwtOptions> jwtOptions) : IAuthService
{
    private readonly JwtOptions _jwt = jwtOptions.Value;

    public async Task<AuthResult> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        var user = new AppUser
        {
            Id = Guid.NewGuid(),
            UserName = request.Email.Trim(),
            Email = request.Email.Trim(),
            FullName = request.FullName.Trim(),
        };
        var result = await users.CreateAsync(user, request.Password);
        if (!result.Succeeded)
            throw new DomainException(string.Join(" ", result.Errors.Select(e => e.Description)));

        await users.AddToRoleAsync(user, Roles.Customer);
        return await IssueAsync(user, ct);
    }

    public async Task<AuthResult> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var user = await users.FindByEmailAsync(request.Email.Trim())
            ?? throw new UnauthorizedException("Invalid email or password.");

        if (await users.IsLockedOutAsync(user))
            throw new UnauthorizedException("This account is locked. Try again later or contact support.");

        if (!await users.CheckPasswordAsync(user, request.Password))
        {
            await users.AccessFailedAsync(user);
            throw new UnauthorizedException("Invalid email or password.");
        }

        await users.ResetAccessFailedCountAsync(user);
        return await IssueAsync(user, ct);
    }

    public async Task<AuthResult> RefreshAsync(string refreshToken, CancellationToken ct = default)
    {
        var hash = Hash(refreshToken);
        var stored = await db.RefreshTokens.Include(t => t.User).FirstOrDefaultAsync(t => t.TokenHash == hash, ct)
            ?? throw new UnauthorizedException("Session expired. Please sign in again.");

        if (!stored.IsActive)
        {
            // A revoked token being replayed means it was probably stolen: end every session for this user.
            if (stored.RevokedAt is not null)
            {
                await db.RefreshTokens.Where(t => t.UserId == stored.UserId && t.RevokedAt == null)
                    .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, DateTime.UtcNow), ct);
            }
            throw new UnauthorizedException("Session expired. Please sign in again.");
        }

        if (await users.IsLockedOutAsync(stored.User))
            throw new UnauthorizedException("This account is locked.");

        stored.RevokedAt = DateTime.UtcNow;
        return await IssueAsync(stored.User, ct);
    }

    public async Task LogoutAsync(string refreshToken, CancellationToken ct = default)
    {
        var hash = Hash(refreshToken);
        await db.RefreshTokens.Where(t => t.TokenHash == hash && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, DateTime.UtcNow), ct);
    }

    private async Task<AuthResult> IssueAsync(AppUser user, CancellationToken ct)
    {
        var roles = (await users.GetRolesAsync(user)).ToList();
        var expires = DateTime.UtcNow.AddMinutes(_jwt.AccessTokenMinutes);

        var claims = new List<Claim>
        {
            new("sub", user.Id.ToString()),
            new("email", user.Email!),
            new("name", user.FullName),
            new("jti", Guid.NewGuid().ToString()),
        };
        claims.AddRange(roles.Select(r => new Claim("role", r)));

        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.Key)), SecurityAlgorithms.HmacSha256);
        var jwt = new JwtSecurityToken(_jwt.Issuer, _jwt.Audience, claims, expires: expires, signingCredentials: credentials);
        var accessToken = new JwtSecurityTokenHandler().WriteToken(jwt);

        var refreshToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(48));
        var refreshExpires = DateTime.UtcNow.AddDays(_jwt.RefreshTokenDays);
        db.RefreshTokens.Add(new RefreshToken { UserId = user.Id, TokenHash = Hash(refreshToken), ExpiresAt = refreshExpires });
        await db.SaveChangesAsync(ct);

        var response = new AuthResponse(accessToken, expires, new UserDto(user.Id, user.Email!, user.FullName, roles));
        return new AuthResult(response, refreshToken, refreshExpires);
    }

    private static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}

public class IdentityService(UserManager<AppUser> users, AppDbContext db) : IIdentityService
{
    public async Task AddToRoleAsync(Guid userId, string role)
    {
        var user = await RequireAsync(userId);
        if (!await users.IsInRoleAsync(user, role)) await users.AddToRoleAsync(user, role);
    }

    public async Task RemoveFromRoleAsync(Guid userId, string role)
    {
        var user = await RequireAsync(userId);
        if (await users.IsInRoleAsync(user, role)) await users.RemoveFromRoleAsync(user, role);
    }

    public async Task SetSuspendedAsync(Guid userId, bool suspended)
    {
        var user = await RequireAsync(userId);
        if (suspended && await users.IsInRoleAsync(user, Roles.Admin))
            throw new DomainException("Administrators cannot be suspended.");

        await users.SetLockoutEnabledAsync(user, true);
        await users.SetLockoutEndDateAsync(user, suspended ? DateTimeOffset.MaxValue : null);
        if (suspended)
        {
            await db.RefreshTokens.Where(t => t.UserId == userId && t.RevokedAt == null)
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, DateTime.UtcNow));
        }
    }

    public async Task<PagedResult<UserListItemDto>> GetUsersAsync(string? search, int page, int pageSize, CancellationToken ct = default)
    {
        (page, pageSize) = Paging.Normalize(page, pageSize, max: 100);
        var query = db.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(u => u.Email!.ToLower().Contains(term) || u.FullName.ToLower().Contains(term));
        }

        var total = await query.CountAsync(ct);
        var now = DateTimeOffset.UtcNow;
        var rows = await query.OrderBy(u => u.Email)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(u => new
            {
                u.Id, u.Email, u.FullName, u.LockoutEnd,
                Roles = db.UserRoles.Where(ur => ur.UserId == u.Id)
                    .Join(db.Roles, ur => ur.RoleId, r => r.Id, (_, r) => r.Name!).ToList(),
            })
            .ToListAsync(ct);

        var items = rows.Select(u => new UserListItemDto(u.Id, u.Email!, u.FullName, u.Roles, u.LockoutEnd > now)).ToList();
        return new PagedResult<UserListItemDto>(items, page, pageSize, total);
    }

    public Task<int> CountUsersAsync(CancellationToken ct = default) => db.Users.CountAsync(ct);

    private async Task<AppUser> RequireAsync(Guid userId) =>
        await users.FindByIdAsync(userId.ToString()) ?? throw new NotFoundException("User not found.");
}
