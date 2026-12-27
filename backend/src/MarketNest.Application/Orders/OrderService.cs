using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using MarketNest.Application.Carts;
using MarketNest.Domain;
using Microsoft.EntityFrameworkCore;

namespace MarketNest.Application.Orders;

public record AddressDto(
    [Required, MaxLength(100)] string FullName,
    [Required, MaxLength(200)] string Line1,
    [MaxLength(200)] string? Line2,
    [Required, MaxLength(100)] string City,
    [Required, MaxLength(20)] string PostalCode,
    [Required, MaxLength(100)] string Country,
    [Required, MaxLength(30)] string Phone);

public record CheckoutRequest([Required] AddressDto ShippingAddress);

public record OrderItemDto(
    Guid Id, string ProductName, string VariantName, string Sku, string? ImageUrl,
    decimal UnitPrice, int Quantity, decimal LineTotal);

public record SellerOrderDto(
    Guid Id, Guid SellerId, string StoreName, decimal Subtotal, OrderStatus Status,
    string? TrackingNumber, IReadOnlyList<OrderItemDto> Items);

public record OrderDto(
    Guid Id, string OrderNumber, decimal Total, OrderStatus Status, DateTime CreatedAt,
    AddressDto ShippingAddress, IReadOnlyList<SellerOrderDto> SellerOrders);

public record OrderSummaryDto(
    Guid Id, string OrderNumber, decimal Total, OrderStatus Status, DateTime CreatedAt, int ItemCount);

public class OrderService(IAppDbContext db, IPaymentGateway payments)
{
    /// <summary>
    /// Turns the customer's cart into a paid order: one sub-order per seller, stock decremented,
    /// cart emptied. All in one save, so a stock conflict leaves nothing behind.
    /// </summary>
    public async Task<OrderDto> CheckoutAsync(Guid customerId, CheckoutRequest request, CancellationToken ct = default)
    {
        var cart = await db.Carts
            .Include(c => c.Items).ThenInclude(i => i.Variant).ThenInclude(v => v.Product).ThenInclude(p => p.Images)
            .Include(c => c.Items).ThenInclude(i => i.Variant).ThenInclude(v => v.Product).ThenInclude(p => p.Seller)
            .AsSplitQuery()
            .FirstOrDefaultAsync(c => c.UserId == customerId, ct);
        if (cart is null || cart.Items.Count == 0) throw new DomainException("Your cart is empty.");

        var order = new Order
        {
            CustomerId = customerId,
            OrderNumber = NewOrderNumber(),
            ShippingAddress = ToAddress(request.ShippingAddress),
        };

        foreach (var group in cart.Items.GroupBy(i => i.Variant.Product.SellerId))
        {
            var sellerOrder = new SellerOrder { OrderId = order.Id, SellerId = group.Key };
            foreach (var line in group)
            {
                var variant = line.Variant;
                if (!CartService.IsPurchasable(variant))
                    throw new DomainException($"'{variant.Product.Name}' is no longer available. Remove it to continue.");

                variant.RemoveStock(line.Quantity);
                sellerOrder.Items.Add(new OrderItem
                {
                    SellerOrderId = sellerOrder.Id,
                    VariantId = variant.Id,
                    ProductName = variant.Product.Name,
                    VariantName = variant.Name,
                    Sku = variant.Sku,
                    ImageUrl = variant.Product.Images.OrderBy(i => i.SortOrder).Select(i => i.Url).FirstOrDefault(),
                    UnitPrice = variant.Price,
                    Quantity = line.Quantity,
                });
            }
            sellerOrder.Subtotal = sellerOrder.Items.Sum(i => i.LineTotal);
            order.SellerOrders.Add(sellerOrder);
        }
        order.Total = order.SellerOrders.Sum(s => s.Subtotal);

        var paymentReference = await payments.ChargeAsync(order.OrderNumber, order.Total, ct);
        order.MarkPaid(paymentReference);

        db.Orders.Add(order);
        db.CartItems.RemoveRange(cart.Items);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Someone else bought the same stock between our read and write.
            await payments.RefundAsync(paymentReference, CancellationToken.None);
            throw new DomainException("Stock changed while you were checking out. Please review your cart and try again.");
        }

        return await GetAsync(customerId, order.Id, ct);
    }

    public async Task<PagedResult<OrderSummaryDto>> ListAsync(Guid customerId, int page, int pageSize, CancellationToken ct = default)
    {
        (page, pageSize) = Paging.Normalize(page, pageSize);
        var query = db.Orders.AsNoTracking().Where(o => o.CustomerId == customerId);
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(o => o.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(o => new OrderSummaryDto(o.Id, o.OrderNumber, o.Total, o.Status, o.CreatedAt,
                o.SellerOrders.SelectMany(s => s.Items).Sum(i => (int?)i.Quantity) ?? 0))
            .ToListAsync(ct);
        return new PagedResult<OrderSummaryDto>(items, page, pageSize, total);
    }

    public async Task<OrderDto> GetAsync(Guid customerId, Guid orderId, CancellationToken ct = default)
    {
        var order = await WithDetails(db.Orders.AsNoTracking())
            .FirstOrDefaultAsync(o => o.Id == orderId && o.CustomerId == customerId, ct)
            ?? throw new NotFoundException("Order not found.");
        return ToDto(order);
    }

    public async Task<OrderDto> CancelAsync(Guid customerId, Guid orderId, CancellationToken ct = default)
    {
        var order = await WithDetails(db.Orders)
            .Include(o => o.SellerOrders).ThenInclude(s => s.Items).ThenInclude(i => i.Variant)
            .FirstOrDefaultAsync(o => o.Id == orderId && o.CustomerId == customerId, ct)
            ?? throw new NotFoundException("Order not found.");

        var wasPaid = order.Status == OrderStatus.Paid;
        order.Cancel();
        foreach (var item in order.SellerOrders.SelectMany(s => s.Items))
            item.Variant.Restock(item.Quantity);

        await db.SaveChangesAsync(ct);
        if (wasPaid && order.PaymentReference is { } reference)
            await payments.RefundAsync(reference, ct);
        return ToDto(order);
    }

    internal static IQueryable<Order> WithDetails(IQueryable<Order> orders) =>
        orders
            .Include(o => o.SellerOrders).ThenInclude(s => s.Items)
            .Include(o => o.SellerOrders).ThenInclude(s => s.Seller)
            .AsSplitQuery();

    internal static OrderDto ToDto(Order o) => new(
        o.Id, o.OrderNumber, o.Total, o.Status, o.CreatedAt, ToDto(o.ShippingAddress),
        o.SellerOrders.OrderBy(s => s.Seller.StoreName).Select(s => new SellerOrderDto(
            s.Id, s.SellerId, s.Seller.StoreName, s.Subtotal, s.Status, s.TrackingNumber,
            s.Items.Select(ToDto).ToList())).ToList());

    internal static OrderItemDto ToDto(OrderItem i) =>
        new(i.Id, i.ProductName, i.VariantName, i.Sku, i.ImageUrl, i.UnitPrice, i.Quantity, i.LineTotal);

    internal static AddressDto ToDto(Address a) =>
        new(a.FullName, a.Line1, a.Line2, a.City, a.PostalCode, a.Country, a.Phone);

    private static Address ToAddress(AddressDto a) => new()
    {
        FullName = a.FullName.Trim(), Line1 = a.Line1.Trim(), Line2 = a.Line2?.Trim(), City = a.City.Trim(),
        PostalCode = a.PostalCode.Trim(), Country = a.Country.Trim(), Phone = a.Phone.Trim(),
    };

    private static string NewOrderNumber() =>
        $"MN-{DateTime.UtcNow:yyMMdd}-{RandomNumberGenerator.GetHexString(6)}";
}
