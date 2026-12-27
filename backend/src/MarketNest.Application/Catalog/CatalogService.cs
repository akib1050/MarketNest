using MarketNest.Domain;
using Microsoft.EntityFrameworkCore;

namespace MarketNest.Application.Catalog;

public record CategoryDto(Guid Id, string Name, string Slug, Guid? ParentId, List<CategoryDto> Children);

public record ProductListItemDto(
    Guid Id, string Name, string Slug, string? Brand, decimal Price, string? ImageUrl,
    bool InStock, string StoreName, string CategoryName);

public record VariantDto(Guid Id, string Sku, string Name, decimal Price, int Stock);

public record ProductDetailDto(
    Guid Id, string Name, string Slug, string Description, string? Brand,
    string CategoryName, string CategorySlug, Guid SellerId, string StoreName,
    IReadOnlyList<string> Images, IReadOnlyList<VariantDto> Variants);

public class ProductQuery
{
    public string? Search { get; set; }
    /// <summary>Category slug. Includes products in its subcategories.</summary>
    public string? Category { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public bool? InStock { get; set; }
    /// <summary>newest | price_asc | price_desc | name</summary>
    public string Sort { get; set; } = "newest";
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 12;
}

public class CatalogService(IAppDbContext db)
{
    public async Task<List<CategoryDto>> GetCategoryTreeAsync(CancellationToken ct = default)
    {
        var all = await db.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync(ct);
        var dtos = all.ToDictionary(c => c.Id, c => new CategoryDto(c.Id, c.Name, c.Slug, c.ParentId, []));
        var roots = new List<CategoryDto>();
        foreach (var dto in dtos.Values)
        {
            if (dto.ParentId is { } parentId && dtos.TryGetValue(parentId, out var parent)) parent.Children.Add(dto);
            else roots.Add(dto);
        }
        return roots;
    }

    public async Task<PagedResult<ProductListItemDto>> SearchAsync(ProductQuery query, CancellationToken ct = default)
    {
        var (page, pageSize) = Paging.Normalize(query.Page, query.PageSize);

        var products = db.Products.AsNoTracking()
            .Where(p => p.Status == ProductStatus.Active && p.Seller.Status == SellerStatus.Approved);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            // Lower-casing both sides keeps search case-insensitive on PostgreSQL, whose default collation is not.
            var term = query.Search.Trim().ToLower();
            products = products.Where(p =>
                p.Name.ToLower().Contains(term) || p.Description.ToLower().Contains(term)
                || (p.Brand != null && p.Brand.ToLower().Contains(term)));
        }

        if (!string.IsNullOrWhiteSpace(query.Category))
        {
            var categoryIds = await CategoryAndDescendantIdsAsync(query.Category, ct);
            products = products.Where(p => categoryIds.Contains(p.CategoryId));
        }

        var rows = products.Select(p => new
        {
            Product = p,
            Price = p.Variants.Min(v => (decimal?)v.Price) ?? 0,
            Stock = p.Variants.Sum(v => (int?)v.Stock) ?? 0,
        });

        if (query.MinPrice is { } min) rows = rows.Where(r => r.Price >= min);
        if (query.MaxPrice is { } max) rows = rows.Where(r => r.Price <= max);
        if (query.InStock == true) rows = rows.Where(r => r.Stock > 0);

        rows = query.Sort switch
        {
            "price_asc" => rows.OrderBy(r => r.Price).ThenBy(r => r.Product.Name),
            "price_desc" => rows.OrderByDescending(r => r.Price).ThenBy(r => r.Product.Name),
            "name" => rows.OrderBy(r => r.Product.Name),
            _ => rows.OrderByDescending(r => r.Product.CreatedAt).ThenBy(r => r.Product.Name),
        };

        var total = await rows.CountAsync(ct);
        var items = await rows
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(r => new ProductListItemDto(
                r.Product.Id, r.Product.Name, r.Product.Slug, r.Product.Brand, r.Price,
                r.Product.Images.OrderBy(i => i.SortOrder).Select(i => i.Url).FirstOrDefault(),
                r.Stock > 0, r.Product.Seller.StoreName, r.Product.Category.Name))
            .ToListAsync(ct);

        return new PagedResult<ProductListItemDto>(items, page, pageSize, total);
    }

    public async Task<ProductDetailDto> GetBySlugAsync(string slug, CancellationToken ct = default)
    {
        var p = await db.Products.AsNoTracking()
            .Include(x => x.Variants).Include(x => x.Images).Include(x => x.Category).Include(x => x.Seller)
            .AsSplitQuery()
            .FirstOrDefaultAsync(x => x.Slug == slug && x.Status == ProductStatus.Active
                                      && x.Seller.Status == SellerStatus.Approved, ct)
            ?? throw new NotFoundException("Product not found.");

        return new ProductDetailDto(
            p.Id, p.Name, p.Slug, p.Description, p.Brand, p.Category.Name, p.Category.Slug,
            p.SellerId, p.Seller.StoreName,
            p.Images.OrderBy(i => i.SortOrder).Select(i => i.Url).ToList(),
            p.Variants.OrderBy(v => v.Price).Select(v => new VariantDto(v.Id, v.Sku, v.Name, v.Price, v.Stock)).ToList());
    }

    private async Task<List<Guid>> CategoryAndDescendantIdsAsync(string slug, CancellationToken ct)
    {
        var all = await db.Categories.AsNoTracking().Select(c => new { c.Id, c.Slug, c.ParentId }).ToListAsync(ct);
        var root = all.FirstOrDefault(c => c.Slug == slug);
        if (root is null) return [];

        var ids = new List<Guid> { root.Id };
        for (var i = 0; i < ids.Count; i++)
            ids.AddRange(all.Where(c => c.ParentId == ids[i]).Select(c => c.Id));
        return ids;
    }
}
