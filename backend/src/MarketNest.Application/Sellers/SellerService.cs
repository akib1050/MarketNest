using System.ComponentModel.DataAnnotations;
using MarketNest.Application.Catalog;
using MarketNest.Application.Orders;
using MarketNest.Domain;
using Microsoft.EntityFrameworkCore;

namespace MarketNest.Application.Sellers;

public record SellerApplicationRequest(
    [Required, MinLength(3), MaxLength(80)] string StoreName,
    [MaxLength(1000)] string? Description);

public record SellerProfileDto(Guid Id, string StoreName, string Slug, string? Description, SellerStatus Status, decimal CommissionRate);

public record VariantInput(
    Guid? Id,
    [Required, MaxLength(64)] string Sku,
    [Required, MaxLength(100)] string Name,
    [Range(0.01, 1_000_000)] decimal Price,
    [Range(0, 1_000_000)] int Stock);

public record ProductUpsertRequest(
    [Required, MaxLength(200)] string Name,
    [Required, MaxLength(8000)] string Description,
    [MaxLength(100)] string? Brand,
    Guid CategoryId,
    ProductStatus Status,
    [Required, MinLength(1)] List<VariantInput> Variants,
    List<string>? ImageUrls);

public record SellerProductDto(
    Guid Id, string Name, string Slug, string Description, string? Brand, Guid CategoryId, string CategoryName,
    ProductStatus Status, IReadOnlyList<string> Images, IReadOnlyList<VariantDto> Variants, int TotalStock);

public record SellerOrderDetailDto(
    Guid Id, string OrderNumber, DateTime CreatedAt, OrderStatus Status, decimal Subtotal,
    string? TrackingNumber, AddressDto ShippingAddress, IReadOnlyList<OrderItemDto> Items);

public record ShipRequest([Required, MaxLength(100)] string TrackingNumber);

public record SellerDashboardDto(
    decimal Revenue, decimal Earnings, int OrderCount, int OpenOrderCount, int ProductCount, int LowStockCount);

public class SellerService(IAppDbContext db)
{
    public const int LowStockThreshold = 5;

    public async Task<SellerProfileDto?> GetProfileAsync(Guid userId, CancellationToken ct = default)
    {
        var seller = await db.Sellers.AsNoTracking().FirstOrDefaultAsync(s => s.UserId == userId, ct);
        return seller is null ? null : ToDto(seller);
    }

    public async Task<SellerProfileDto> ApplyAsync(Guid userId, SellerApplicationRequest request, CancellationToken ct = default)
    {
        if (await db.Sellers.AnyAsync(s => s.UserId == userId, ct))
            throw new DomainException("You have already applied to become a seller.");

        var name = request.StoreName.Trim();
        if (await db.Sellers.AnyAsync(s => s.StoreName == name, ct))
            throw new DomainException("That store name is taken.");

        var seller = new SellerProfile
        {
            UserId = userId,
            StoreName = name,
            Slug = await UniqueSlugAsync(name, slug => db.Sellers.AnyAsync(s => s.Slug == slug, ct)),
            Description = request.Description?.Trim(),
        };
        db.Sellers.Add(seller);
        await db.SaveChangesAsync(ct);
        return ToDto(seller);
    }

    public async Task<SellerDashboardDto> GetDashboardAsync(Guid userId, CancellationToken ct = default)
    {
        var seller = await RequireApprovedAsync(userId, ct);
        var orders = db.SellerOrders.AsNoTracking().Where(s => s.SellerId == seller.Id);
        var earning = orders.Where(s => s.Status != OrderStatus.Pending && s.Status != OrderStatus.Cancelled
                                        && s.Status != OrderStatus.Refunded);

        var revenue = await earning.SumAsync(s => (decimal?)s.Subtotal, ct) ?? 0;
        return new SellerDashboardDto(
            Revenue: revenue,
            Earnings: Math.Round(revenue * (1 - seller.CommissionRate), 2),
            OrderCount: await earning.CountAsync(ct),
            OpenOrderCount: await orders.CountAsync(s => s.Status == OrderStatus.Paid || s.Status == OrderStatus.Processing, ct),
            ProductCount: await db.Products.CountAsync(p => p.SellerId == seller.Id && p.Status != ProductStatus.Archived, ct),
            LowStockCount: await db.ProductVariants.CountAsync(v =>
                v.Product.SellerId == seller.Id && v.Product.Status == ProductStatus.Active && v.Stock <= LowStockThreshold, ct));
    }

    // ---- Products ----

    public async Task<List<SellerProductDto>> ListProductsAsync(Guid userId, CancellationToken ct = default)
    {
        var seller = await RequireApprovedAsync(userId, ct);
        var products = await ProductsWithDetails(db.Products.AsNoTracking())
            .Where(p => p.SellerId == seller.Id && p.Status != ProductStatus.Archived)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync(ct);
        return products.Select(ToDto).ToList();
    }

    public async Task<SellerProductDto> GetProductAsync(Guid userId, Guid productId, CancellationToken ct = default)
    {
        var seller = await RequireApprovedAsync(userId, ct);
        return ToDto(await LoadOwnProductAsync(db.Products.AsNoTracking(), seller.Id, productId, ct));
    }

    public async Task<SellerProductDto> CreateProductAsync(Guid userId, ProductUpsertRequest request, CancellationToken ct = default)
    {
        var seller = await RequireApprovedAsync(userId, ct);
        await EnsureCategoryExistsAsync(request.CategoryId, ct);

        var product = new Product
        {
            SellerId = seller.Id,
            CategoryId = request.CategoryId,
            Name = request.Name.Trim(),
            Slug = await UniqueSlugAsync(request.Name, slug => db.Products.AnyAsync(p => p.Slug == slug, ct)),
            Description = request.Description.Trim(),
            Brand = string.IsNullOrWhiteSpace(request.Brand) ? null : request.Brand.Trim(),
            Status = request.Status,
        };
        product.Variants = request.Variants.Select(v => new ProductVariant
        {
            ProductId = product.Id, Sku = v.Sku.Trim(), Name = v.Name.Trim(), Price = v.Price, Stock = v.Stock,
        }).ToList();
        product.Images = ToImages(product.Id, request.ImageUrls);

        db.Products.Add(product);
        await db.SaveChangesAsync(ct);
        return await GetProductAsync(userId, product.Id, ct);
    }

    public async Task<SellerProductDto> UpdateProductAsync(Guid userId, Guid productId, ProductUpsertRequest request, CancellationToken ct = default)
    {
        var seller = await RequireApprovedAsync(userId, ct);
        var product = await LoadOwnProductAsync(db.Products, seller.Id, productId, ct);
        await EnsureCategoryExistsAsync(request.CategoryId, ct);

        product.Name = request.Name.Trim();
        product.Description = request.Description.Trim();
        product.Brand = string.IsNullOrWhiteSpace(request.Brand) ? null : request.Brand.Trim();
        product.CategoryId = request.CategoryId;
        product.Status = request.Status;

        var keptIds = request.Variants.Where(v => v.Id.HasValue).Select(v => v.Id!.Value).ToHashSet();
        foreach (var removed in product.Variants.Where(v => !keptIds.Contains(v.Id)).ToList())
        {
            if (await db.OrderItems.AnyAsync(i => i.VariantId == removed.Id, ct))
                throw new DomainException($"Variant '{removed.Sku}' has been ordered and cannot be deleted. Set its stock to 0 instead.");
            product.Variants.Remove(removed);
            db.ProductVariants.Remove(removed);
        }
        foreach (var input in request.Variants)
        {
            var variant = input.Id is { } id ? product.Variants.FirstOrDefault(v => v.Id == id) : null;
            if (variant is null)
            {
                variant = new ProductVariant { ProductId = product.Id };
                product.Variants.Add(variant);
                db.ProductVariants.Add(variant);
            }
            variant.Sku = input.Sku.Trim();
            variant.Name = input.Name.Trim();
            variant.Price = input.Price;
            variant.Stock = input.Stock;
        }

        db.ProductImages.RemoveRange(product.Images);
        var images = ToImages(product.Id, request.ImageUrls);
        db.ProductImages.AddRange(images);

        await db.SaveChangesAsync(ct);
        return await GetProductAsync(userId, product.Id, ct);
    }

    /// <summary>Archives rather than deletes, because past orders still point at the variants.</summary>
    public async Task ArchiveProductAsync(Guid userId, Guid productId, CancellationToken ct = default)
    {
        var seller = await RequireApprovedAsync(userId, ct);
        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == productId && p.SellerId == seller.Id, ct)
            ?? throw new NotFoundException("Product not found.");
        product.Status = ProductStatus.Archived;
        await db.SaveChangesAsync(ct);
    }

    // ---- Orders ----

    public async Task<PagedResult<SellerOrderDetailDto>> ListOrdersAsync(
        Guid userId, OrderStatus? status, int page, int pageSize, CancellationToken ct = default)
    {
        var seller = await RequireApprovedAsync(userId, ct);
        (page, pageSize) = Paging.Normalize(page, pageSize);

        var query = db.SellerOrders.AsNoTracking().Where(s => s.SellerId == seller.Id && s.Status != OrderStatus.Pending);
        if (status is { } wanted) query = query.Where(s => s.Status == wanted);

        var total = await query.CountAsync(ct);
        var orders = await query.Include(s => s.Order).Include(s => s.Items)
            .OrderByDescending(s => s.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync(ct);
        return new PagedResult<SellerOrderDetailDto>(orders.Select(ToDto).ToList(), page, pageSize, total);
    }

    public Task<SellerOrderDetailDto> StartProcessingAsync(Guid userId, Guid sellerOrderId, CancellationToken ct = default) =>
        ChangeOrderAsync(userId, sellerOrderId, so => so.StartProcessing(), ct);

    public Task<SellerOrderDetailDto> ShipAsync(Guid userId, Guid sellerOrderId, ShipRequest request, CancellationToken ct = default) =>
        ChangeOrderAsync(userId, sellerOrderId, so => so.Ship(request.TrackingNumber), ct);

    public Task<SellerOrderDetailDto> DeliverAsync(Guid userId, Guid sellerOrderId, CancellationToken ct = default) =>
        ChangeOrderAsync(userId, sellerOrderId, so => so.Deliver(), ct);

    private async Task<SellerOrderDetailDto> ChangeOrderAsync(
        Guid userId, Guid sellerOrderId, Action<SellerOrder> change, CancellationToken ct)
    {
        var seller = await RequireApprovedAsync(userId, ct);
        var sellerOrder = await db.SellerOrders
            .Include(s => s.Items)
            .Include(s => s.Order).ThenInclude(o => o.SellerOrders)
            .FirstOrDefaultAsync(s => s.Id == sellerOrderId && s.SellerId == seller.Id, ct)
            ?? throw new NotFoundException("Order not found.");

        change(sellerOrder);
        sellerOrder.Order.RefreshStatus();
        await db.SaveChangesAsync(ct);
        return ToDto(sellerOrder);
    }

    // ---- Helpers ----

    private async Task<SellerProfile> RequireApprovedAsync(Guid userId, CancellationToken ct)
    {
        var seller = await db.Sellers.AsNoTracking().FirstOrDefaultAsync(s => s.UserId == userId, ct)
            ?? throw new ForbiddenException("You do not have a seller account.");
        if (seller.Status != SellerStatus.Approved)
            throw new ForbiddenException($"Your seller account is {seller.Status.ToString().ToLowerInvariant()}.");
        return seller;
    }

    private async Task EnsureCategoryExistsAsync(Guid categoryId, CancellationToken ct)
    {
        if (!await db.Categories.AnyAsync(c => c.Id == categoryId, ct))
            throw new DomainException("Choose a valid category.");
    }

    private static async Task<Product> LoadOwnProductAsync(IQueryable<Product> products, Guid sellerId, Guid productId, CancellationToken ct) =>
        await ProductsWithDetails(products)
            .FirstOrDefaultAsync(p => p.Id == productId && p.SellerId == sellerId && p.Status != ProductStatus.Archived, ct)
        ?? throw new NotFoundException("Product not found.");

    private static IQueryable<Product> ProductsWithDetails(IQueryable<Product> products) =>
        products.Include(p => p.Variants).Include(p => p.Images).Include(p => p.Category).AsSplitQuery();

    private static List<ProductImage> ToImages(Guid productId, List<string>? urls) =>
        (urls ?? [])
            .Where(u => Uri.TryCreate(u, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https")
            .Select((url, index) => new ProductImage { ProductId = productId, Url = url.Trim(), SortOrder = index })
            .ToList();

    internal static async Task<string> UniqueSlugAsync(string name, Func<string, Task<bool>> exists)
    {
        var baseSlug = Slug.From(name);
        var slug = baseSlug;
        for (var n = 2; await exists(slug); n++) slug = $"{baseSlug}-{n}";
        return slug;
    }

    internal static SellerProfileDto ToDto(SellerProfile s) =>
        new(s.Id, s.StoreName, s.Slug, s.Description, s.Status, s.CommissionRate);

    private static SellerProductDto ToDto(Product p) => new(
        p.Id, p.Name, p.Slug, p.Description, p.Brand, p.CategoryId, p.Category.Name, p.Status,
        p.Images.OrderBy(i => i.SortOrder).Select(i => i.Url).ToList(),
        p.Variants.OrderBy(v => v.CreatedAt).Select(v => new VariantDto(v.Id, v.Sku, v.Name, v.Price, v.Stock)).ToList(),
        p.Variants.Sum(v => v.Stock));

    private static SellerOrderDetailDto ToDto(SellerOrder s) => new(
        s.Id, s.Order.OrderNumber, s.CreatedAt, s.Status, s.Subtotal, s.TrackingNumber,
        OrderService.ToDto(s.Order.ShippingAddress), s.Items.Select(OrderService.ToDto).ToList());
}
