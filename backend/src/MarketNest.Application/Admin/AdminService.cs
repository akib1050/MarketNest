using System.ComponentModel.DataAnnotations;
using MarketNest.Application.Orders;
using MarketNest.Application.Sellers;
using MarketNest.Domain;
using Microsoft.EntityFrameworkCore;

namespace MarketNest.Application.Admin;

public record AdminStatsDto(
    decimal GrossMerchandiseValue, int OrderCount, int UserCount, int ActiveSellerCount,
    int PendingSellerCount, int ActiveProductCount);

public record AdminSellerDto(
    Guid Id, Guid UserId, string StoreName, string? Description, SellerStatus Status,
    decimal CommissionRate, DateTime CreatedAt, int ProductCount);

public record SetSellerStatusRequest(SellerStatus Status);

public record CategoryUpsertRequest([Required, MaxLength(100)] string Name, Guid? ParentId);

public record AdminOrderDto(
    Guid Id, string OrderNumber, decimal Total, OrderStatus Status, DateTime CreatedAt,
    string CustomerName, int SellerCount);

public class AdminService(IAppDbContext db, IIdentityService identity)
{
    public async Task<AdminStatsDto> GetStatsAsync(CancellationToken ct = default)
    {
        var paidOrders = db.Orders.AsNoTracking().Where(o =>
            o.Status != OrderStatus.Pending && o.Status != OrderStatus.Cancelled && o.Status != OrderStatus.Refunded);

        return new AdminStatsDto(
            GrossMerchandiseValue: await paidOrders.SumAsync(o => (decimal?)o.Total, ct) ?? 0,
            OrderCount: await paidOrders.CountAsync(ct),
            UserCount: await identity.CountUsersAsync(ct),
            ActiveSellerCount: await db.Sellers.CountAsync(s => s.Status == SellerStatus.Approved, ct),
            PendingSellerCount: await db.Sellers.CountAsync(s => s.Status == SellerStatus.Pending, ct),
            ActiveProductCount: await db.Products.CountAsync(p => p.Status == ProductStatus.Active, ct));
    }

    public async Task<List<AdminSellerDto>> ListSellersAsync(SellerStatus? status, CancellationToken ct = default)
    {
        var query = db.Sellers.AsNoTracking();
        if (status is { } wanted) query = query.Where(s => s.Status == wanted);
        return await query.OrderByDescending(s => s.CreatedAt)
            .Select(s => new AdminSellerDto(
                s.Id, s.UserId, s.StoreName, s.Description, s.Status, s.CommissionRate, s.CreatedAt,
                db.Products.Count(p => p.SellerId == s.Id && p.Status != ProductStatus.Archived)))
            .ToListAsync(ct);
    }

    /// <summary>Approving grants the Seller role; any other status takes it away.</summary>
    public async Task<SellerProfileDto> SetSellerStatusAsync(Guid sellerId, SellerStatus status, CancellationToken ct = default)
    {
        var seller = await db.Sellers.FirstOrDefaultAsync(s => s.Id == sellerId, ct)
            ?? throw new NotFoundException("Seller not found.");

        seller.Status = status;
        await db.SaveChangesAsync(ct);

        if (status == SellerStatus.Approved) await identity.AddToRoleAsync(seller.UserId, Roles.Seller);
        else await identity.RemoveFromRoleAsync(seller.UserId, Roles.Seller);

        return SellerService.ToDto(seller);
    }

    public async Task<Guid> CreateCategoryAsync(CategoryUpsertRequest request, CancellationToken ct = default)
    {
        if (request.ParentId is { } parentId && !await db.Categories.AnyAsync(c => c.Id == parentId, ct))
            throw new DomainException("Parent category does not exist.");

        var category = new Category
        {
            Name = request.Name.Trim(),
            Slug = await SellerService.UniqueSlugAsync(request.Name, slug => db.Categories.AnyAsync(c => c.Slug == slug, ct)),
            ParentId = request.ParentId,
        };
        db.Categories.Add(category);
        await db.SaveChangesAsync(ct);
        return category.Id;
    }

    public async Task DeleteCategoryAsync(Guid categoryId, CancellationToken ct = default)
    {
        var category = await db.Categories.FirstOrDefaultAsync(c => c.Id == categoryId, ct)
            ?? throw new NotFoundException("Category not found.");
        if (await db.Categories.AnyAsync(c => c.ParentId == categoryId, ct))
            throw new DomainException("Remove its subcategories first.");
        if (await db.Products.AnyAsync(p => p.CategoryId == categoryId, ct))
            throw new DomainException("This category still has products.");

        db.Categories.Remove(category);
        await db.SaveChangesAsync(ct);
    }

    public async Task<PagedResult<AdminOrderDto>> ListOrdersAsync(OrderStatus? status, int page, int pageSize, CancellationToken ct = default)
    {
        (page, pageSize) = Paging.Normalize(page, pageSize);
        var query = db.Orders.AsNoTracking();
        if (status is { } wanted) query = query.Where(o => o.Status == wanted);

        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(o => o.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(o => new AdminOrderDto(o.Id, o.OrderNumber, o.Total, o.Status, o.CreatedAt,
                o.ShippingAddress.FullName, o.SellerOrders.Count))
            .ToListAsync(ct);
        return new PagedResult<AdminOrderDto>(items, page, pageSize, total);
    }

    public async Task<OrderDto> GetOrderAsync(Guid orderId, CancellationToken ct = default)
    {
        var order = await OrderService.WithDetails(db.Orders.AsNoTracking())
            .FirstOrDefaultAsync(o => o.Id == orderId, ct)
            ?? throw new NotFoundException("Order not found.");
        return OrderService.ToDto(order);
    }
}
