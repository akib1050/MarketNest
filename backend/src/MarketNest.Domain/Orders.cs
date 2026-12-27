namespace MarketNest.Domain;

public enum OrderStatus { Pending, Paid, Processing, Shipped, Delivered, Cancelled, Refunded }

public class Address
{
    public string FullName { get; set; } = "";
    public string Line1 { get; set; } = "";
    public string? Line2 { get; set; }
    public string City { get; set; } = "";
    public string PostalCode { get; set; } = "";
    public string Country { get; set; } = "";
    public string Phone { get; set; } = "";
}

/// <summary>What the customer bought in one checkout. Split into one <see cref="SellerOrder"/> per seller.</summary>
public class Order : Entity
{
    public Guid CustomerId { get; set; }
    public string OrderNumber { get; set; } = "";
    public decimal Total { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public Address ShippingAddress { get; set; } = new();
    public string? PaymentReference { get; set; }
    public DateTime? PaidAt { get; set; }
    public List<SellerOrder> SellerOrders { get; set; } = [];

    public void MarkPaid(string paymentReference)
    {
        if (Status != OrderStatus.Pending)
            throw new DomainException($"Order {OrderNumber} cannot be paid from status {Status}.");
        Status = OrderStatus.Paid;
        PaymentReference = paymentReference;
        PaidAt = DateTime.UtcNow;
        foreach (var so in SellerOrders) so.Status = OrderStatus.Paid;
    }

    /// <summary>A customer may cancel only before any seller has started work on it.</summary>
    public void Cancel()
    {
        if (Status is not (OrderStatus.Pending or OrderStatus.Paid))
            throw new DomainException($"Order {OrderNumber} can no longer be cancelled.");
        Status = OrderStatus.Cancelled;
        foreach (var so in SellerOrders) so.Status = OrderStatus.Cancelled;
    }

    /// <summary>Derives the overall status from the seller sub-orders after one of them changes.</summary>
    public void RefreshStatus()
    {
        var active = SellerOrders.Where(s => s.Status != OrderStatus.Cancelled).ToList();
        if (active.Count == 0) { Status = OrderStatus.Cancelled; return; }

        if (active.All(s => s.Status == OrderStatus.Delivered))
            Status = OrderStatus.Delivered;
        else if (active.All(s => s.Status is OrderStatus.Shipped or OrderStatus.Delivered))
            Status = OrderStatus.Shipped;
        else if (active.Any(s => s.Status is OrderStatus.Processing or OrderStatus.Shipped or OrderStatus.Delivered))
            Status = OrderStatus.Processing;
    }
}

public class SellerOrder : Entity
{
    public Guid OrderId { get; set; }
    public Order Order { get; set; } = null!;
    public Guid SellerId { get; set; }
    public SellerProfile Seller { get; set; } = null!;
    public decimal Subtotal { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public string? TrackingNumber { get; set; }
    public List<OrderItem> Items { get; set; } = [];

    public void StartProcessing()
    {
        Require(OrderStatus.Paid, "start processing");
        Status = OrderStatus.Processing;
    }

    public void Ship(string trackingNumber)
    {
        if (string.IsNullOrWhiteSpace(trackingNumber))
            throw new DomainException("A tracking number is required to ship.");
        Require(OrderStatus.Processing, "ship");
        Status = OrderStatus.Shipped;
        TrackingNumber = trackingNumber.Trim();
    }

    public void Deliver()
    {
        Require(OrderStatus.Shipped, "mark delivered");
        Status = OrderStatus.Delivered;
    }

    private void Require(OrderStatus expected, string action)
    {
        if (Status != expected)
            throw new DomainException($"Cannot {action}: order is {Status}, expected {expected}.");
    }
}

public class OrderItem : Entity
{
    public Guid SellerOrderId { get; set; }
    public Guid VariantId { get; set; }
    public ProductVariant Variant { get; set; } = null!;
    public string ProductName { get; set; } = "";
    public string VariantName { get; set; } = "";
    public string Sku { get; set; } = "";
    public string? ImageUrl { get; set; }
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public decimal LineTotal => UnitPrice * Quantity;
}
