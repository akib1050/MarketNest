using System.ComponentModel.DataAnnotations;
using MarketNest.Domain;
using Microsoft.EntityFrameworkCore;

namespace MarketNest.Application.Carts;

public record CartItemDto(
    Guid Id, Guid VariantId, string ProductName, string ProductSlug, string VariantName, string? ImageUrl,
    string StoreName, decimal UnitPrice, int Quantity, int Stock, bool Available, decimal LineTotal);

public record CartDto(IReadOnlyList<CartItemDto> Items, int ItemCount, decimal Subtotal);

public record AddCartItemRequest(Guid VariantId, [Range(1, Cart.MaxQuantityPerItem)] int Quantity = 1);

public record UpdateCartItemRequest([Range(1, Cart.MaxQuantityPerItem)] int Quantity);

public class CartService(IAppDbContext db)
{
    public async Task<CartDto> GetAsync(Guid userId, CancellationToken ct = default) =>
        ToDto(await LoadAsync(userId, ct));

    public async Task<CartDto> AddItemAsync(Guid userId, AddCartItemRequest request, CancellationToken ct = default)
    {
        var variant = await db.ProductVariants
            .Include(v => v.Product).ThenInclude(p => p.Seller)
            .FirstOrDefaultAsync(v => v.Id == request.VariantId, ct);
        if (variant is null || !IsPurchasable(variant))
            throw new NotFoundException("This product is not available.");

        var cart = await LoadAsync(userId, ct);
        if (cart is null)
        {
            cart = new Cart { UserId = userId };
            db.Carts.Add(cart);
        }

        var isNewLine = cart.Items.All(i => i.VariantId != variant.Id);
        var item = cart.AddItem(variant.Id, request.Quantity);
        EnsureInStock(variant, item.Quantity);
        if (isNewLine) db.CartItems.Add(item);

        await db.SaveChangesAsync(ct);
        return ToDto(await LoadAsync(userId, ct));
    }

    public async Task<CartDto> UpdateItemAsync(Guid userId, Guid itemId, UpdateCartItemRequest request, CancellationToken ct = default)
    {
        var cart = await LoadAsync(userId, ct) ?? throw new NotFoundException("Item is not in the cart.");
        if (cart.Items.All(i => i.Id != itemId)) throw new NotFoundException("Item is not in the cart.");

        var item = cart.SetQuantity(itemId, request.Quantity);
        EnsureInStock(item.Variant, item.Quantity);

        await db.SaveChangesAsync(ct);
        return ToDto(cart);
    }

    public async Task<CartDto> RemoveItemAsync(Guid userId, Guid itemId, CancellationToken ct = default)
    {
        var cart = await LoadAsync(userId, ct);
        var item = cart?.Items.FirstOrDefault(i => i.Id == itemId);
        if (cart is null || item is null) return ToDto(cart);

        cart.Items.Remove(item);
        db.CartItems.Remove(item);
        await db.SaveChangesAsync(ct);
        return ToDto(cart);
    }

    internal static bool IsPurchasable(ProductVariant variant) =>
        variant.Product.Status == ProductStatus.Active && variant.Product.Seller.Status == SellerStatus.Approved;

    private static void EnsureInStock(ProductVariant variant, int wanted)
    {
        if (wanted > variant.Stock)
            throw new DomainException(variant.Stock == 0
                ? "This item is out of stock."
                : $"Only {variant.Stock} available.");
    }

    private Task<Cart?> LoadAsync(Guid userId, CancellationToken ct) =>
        db.Carts
            .Include(c => c.Items).ThenInclude(i => i.Variant).ThenInclude(v => v.Product).ThenInclude(p => p.Images)
            .Include(c => c.Items).ThenInclude(i => i.Variant).ThenInclude(v => v.Product).ThenInclude(p => p.Seller)
            .AsSplitQuery()
            .FirstOrDefaultAsync(c => c.UserId == userId, ct);

    private static CartDto ToDto(Cart? cart)
    {
        if (cart is null) return new CartDto([], 0, 0);

        var items = cart.Items.OrderBy(i => i.CreatedAt).Select(i =>
        {
            var product = i.Variant.Product;
            return new CartItemDto(
                i.Id, i.VariantId, product.Name, product.Slug, i.Variant.Name,
                product.Images.OrderBy(img => img.SortOrder).Select(img => img.Url).FirstOrDefault(),
                product.Seller.StoreName, i.Variant.Price, i.Quantity, i.Variant.Stock,
                IsPurchasable(i.Variant) && i.Variant.Stock >= i.Quantity,
                i.Variant.Price * i.Quantity);
        }).ToList();

        return new CartDto(items, items.Sum(i => i.Quantity), items.Sum(i => i.LineTotal));
    }
}
