using MarketNest.Domain;
using Microsoft.EntityFrameworkCore;

namespace MarketNest.Application;

public interface IAppDbContext
{
    DbSet<SellerProfile> Sellers { get; }
    DbSet<Category> Categories { get; }
    DbSet<Product> Products { get; }
    DbSet<ProductVariant> ProductVariants { get; }
    DbSet<ProductImage> ProductImages { get; }
    DbSet<Cart> Carts { get; }
    DbSet<CartItem> CartItems { get; }
    DbSet<Order> Orders { get; }
    DbSet<SellerOrder> SellerOrders { get; }
    DbSet<OrderItem> OrderItems { get; }
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}

public interface ICurrentUser
{
    /// <summary>Throws <see cref="UnauthorizedException"/> when the request is anonymous.</summary>
    Guid Id { get; }
}

public interface IPaymentGateway
{
    /// <summary>Charges the amount and returns the provider's payment reference.</summary>
    Task<string> ChargeAsync(string orderNumber, decimal amount, CancellationToken ct = default);
    Task RefundAsync(string paymentReference, CancellationToken ct = default);
}

public record UserListItemDto(Guid Id, string Email, string FullName, IReadOnlyList<string> Roles, bool Suspended);

public interface IIdentityService
{
    Task AddToRoleAsync(Guid userId, string role);
    Task RemoveFromRoleAsync(Guid userId, string role);
    Task SetSuspendedAsync(Guid userId, bool suspended);
    Task<PagedResult<UserListItemDto>> GetUsersAsync(string? search, int page, int pageSize, CancellationToken ct = default);
    Task<int> CountUsersAsync(CancellationToken ct = default);
}

public record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
}

public static class Paging
{
    public static (int Page, int PageSize) Normalize(int page, int pageSize, int max = 48) =>
        (Math.Max(1, page), Math.Clamp(pageSize, 1, max));
}

public class NotFoundException(string message) : Exception(message);
public class ForbiddenException(string message) : Exception(message);
public class UnauthorizedException(string message) : Exception(message);
