namespace MarketNest.Domain;

public class Cart : Entity
{
    public const int MaxQuantityPerItem = 99;

    public Guid UserId { get; set; }
    public List<CartItem> Items { get; set; } = [];

    /// <summary>Adds to an existing line or creates one. Returns the affected line.</summary>
    public CartItem AddItem(Guid variantId, int quantity)
    {
        if (quantity <= 0) throw new DomainException("Quantity must be positive.");
        var item = Items.FirstOrDefault(i => i.VariantId == variantId);
        if (item is null)
        {
            item = new CartItem { CartId = Id, VariantId = variantId };
            Items.Add(item);
        }
        item.Quantity = CheckQuantity(item.Quantity + quantity);
        return item;
    }

    public CartItem SetQuantity(Guid itemId, int quantity)
    {
        var item = Items.FirstOrDefault(i => i.Id == itemId)
            ?? throw new DomainException("Item is not in the cart.");
        item.Quantity = CheckQuantity(quantity);
        return item;
    }

    private static int CheckQuantity(int quantity)
    {
        if (quantity <= 0) throw new DomainException("Quantity must be positive.");
        if (quantity > MaxQuantityPerItem)
            throw new DomainException($"You can order at most {MaxQuantityPerItem} of one item.");
        return quantity;
    }
}

public class CartItem : Entity
{
    public Guid CartId { get; set; }
    public Guid VariantId { get; set; }
    public ProductVariant Variant { get; set; } = null!;
    public int Quantity { get; set; }
}
