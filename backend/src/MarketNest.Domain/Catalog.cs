namespace MarketNest.Domain;

public enum ProductStatus { Draft, Active, Archived }

public enum SellerStatus { Pending, Approved, Rejected, Suspended }

public class SellerProfile : Entity
{
    public Guid UserId { get; set; }
    public string StoreName { get; set; } = "";
    public string Slug { get; set; } = "";
    public string? Description { get; set; }
    public SellerStatus Status { get; set; } = SellerStatus.Pending;
    public decimal CommissionRate { get; set; } = 0.10m;
}

public class Category : Entity
{
    public string Name { get; set; } = "";
    public string Slug { get; set; } = "";
    public Guid? ParentId { get; set; }
    public Category? Parent { get; set; }
    public List<Category> Children { get; set; } = [];
}

public class Product : Entity
{
    public Guid SellerId { get; set; }
    public SellerProfile Seller { get; set; } = null!;
    public Guid CategoryId { get; set; }
    public Category Category { get; set; } = null!;
    public string Name { get; set; } = "";
    public string Slug { get; set; } = "";
    public string Description { get; set; } = "";
    public string? Brand { get; set; }
    public ProductStatus Status { get; set; } = ProductStatus.Draft;
    public List<ProductVariant> Variants { get; set; } = [];
    public List<ProductImage> Images { get; set; } = [];
}

public class ProductVariant : Entity
{
    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public string Sku { get; set; } = "";
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
    public int Stock { get; set; }
    public byte[] RowVersion { get; set; } = [];

    public void RemoveStock(int quantity)
    {
        if (quantity <= 0) throw new DomainException("Quantity must be positive.");
        if (quantity > Stock)
            throw new DomainException(Stock == 0
                ? $"'{Sku}' is out of stock."
                : $"Only {Stock} left of '{Sku}'.");
        Stock -= quantity;
    }

    public void Restock(int quantity)
    {
        if (quantity <= 0) throw new DomainException("Quantity must be positive.");
        Stock += quantity;
    }
}

public class ProductImage : Entity
{
    public Guid ProductId { get; set; }
    public string Url { get; set; } = "";
    public int SortOrder { get; set; }
}
