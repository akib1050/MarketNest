using MarketNest.Domain;

namespace MarketNest.UnitTests;

public class ProductVariantTests
{
    [Fact]
    public void RemoveStock_reduces_stock()
    {
        var variant = new ProductVariant { Sku = "A", Stock = 5 };
        variant.RemoveStock(3);
        Assert.Equal(2, variant.Stock);
    }

    [Fact]
    public void RemoveStock_rejects_more_than_available_and_leaves_stock_untouched()
    {
        var variant = new ProductVariant { Sku = "A", Stock = 2 };
        var ex = Assert.Throws<DomainException>(() => variant.RemoveStock(3));
        Assert.Contains("Only 2 left", ex.Message);
        Assert.Equal(2, variant.Stock);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void RemoveStock_rejects_non_positive_quantities(int quantity)
    {
        var variant = new ProductVariant { Stock = 5 };
        Assert.Throws<DomainException>(() => variant.RemoveStock(quantity));
    }
}

public class CartTests
{
    [Fact]
    public void Adding_the_same_variant_twice_merges_into_one_line()
    {
        var cart = new Cart();
        var variantId = Guid.NewGuid();

        cart.AddItem(variantId, 2);
        cart.AddItem(variantId, 3);

        var line = Assert.Single(cart.Items);
        Assert.Equal(5, line.Quantity);
    }

    [Fact]
    public void Different_variants_get_separate_lines()
    {
        var cart = new Cart();
        cart.AddItem(Guid.NewGuid(), 1);
        cart.AddItem(Guid.NewGuid(), 1);
        Assert.Equal(2, cart.Items.Count);
    }

    [Fact]
    public void Quantity_is_capped_per_line()
    {
        var cart = new Cart();
        var variantId = Guid.NewGuid();
        cart.AddItem(variantId, Cart.MaxQuantityPerItem);
        Assert.Throws<DomainException>(() => cart.AddItem(variantId, 1));
    }

    [Fact]
    public void SetQuantity_rejects_unknown_items_and_zero()
    {
        var cart = new Cart();
        var item = cart.AddItem(Guid.NewGuid(), 1);
        Assert.Throws<DomainException>(() => cart.SetQuantity(Guid.NewGuid(), 2));
        Assert.Throws<DomainException>(() => cart.SetQuantity(item.Id, 0));
    }
}

public class OrderTests
{
    private static Order PaidOrderWithTwoSellers()
    {
        var order = new Order { OrderNumber = "MN-TEST" };
        order.SellerOrders.Add(new SellerOrder { OrderId = order.Id });
        order.SellerOrders.Add(new SellerOrder { OrderId = order.Id });
        order.MarkPaid("ref_1");
        return order;
    }

    [Fact]
    public void MarkPaid_moves_order_and_all_sub_orders_to_paid()
    {
        var order = PaidOrderWithTwoSellers();
        Assert.Equal(OrderStatus.Paid, order.Status);
        Assert.All(order.SellerOrders, s => Assert.Equal(OrderStatus.Paid, s.Status));
        Assert.Equal("ref_1", order.PaymentReference);
        Assert.NotNull(order.PaidAt);
    }

    [Fact]
    public void An_order_cannot_be_paid_twice()
    {
        var order = PaidOrderWithTwoSellers();
        Assert.Throws<DomainException>(() => order.MarkPaid("ref_2"));
    }

    [Fact]
    public void Seller_order_must_follow_paid_processing_shipped_delivered()
    {
        var sellerOrder = PaidOrderWithTwoSellers().SellerOrders[0];

        Assert.Throws<DomainException>(() => sellerOrder.Ship("TRACK-1"));
        Assert.Throws<DomainException>(sellerOrder.Deliver);

        sellerOrder.StartProcessing();
        Assert.Throws<DomainException>(() => sellerOrder.Ship("  "));
        sellerOrder.Ship(" TRACK-1 ");
        sellerOrder.Deliver();

        Assert.Equal(OrderStatus.Delivered, sellerOrder.Status);
        Assert.Equal("TRACK-1", sellerOrder.TrackingNumber);
    }

    [Fact]
    public void Overall_status_trails_the_slowest_seller()
    {
        var order = PaidOrderWithTwoSellers();
        var (first, second) = (order.SellerOrders[0], order.SellerOrders[1]);

        first.StartProcessing();
        first.Ship("T1");
        order.RefreshStatus();
        Assert.Equal(OrderStatus.Processing, order.Status);

        second.StartProcessing();
        second.Ship("T2");
        order.RefreshStatus();
        Assert.Equal(OrderStatus.Shipped, order.Status);

        first.Deliver();
        order.RefreshStatus();
        Assert.Equal(OrderStatus.Shipped, order.Status);

        second.Deliver();
        order.RefreshStatus();
        Assert.Equal(OrderStatus.Delivered, order.Status);
    }

    [Fact]
    public void Customer_can_cancel_only_before_a_seller_starts()
    {
        var cancellable = PaidOrderWithTwoSellers();
        cancellable.Cancel();
        Assert.Equal(OrderStatus.Cancelled, cancellable.Status);
        Assert.All(cancellable.SellerOrders, s => Assert.Equal(OrderStatus.Cancelled, s.Status));

        var started = PaidOrderWithTwoSellers();
        started.SellerOrders[0].StartProcessing();
        started.RefreshStatus();
        Assert.Throws<DomainException>(started.Cancel);
    }
}

public class SlugTests
{
    [Theory]
    [InlineData("Home & Kitchen", "home-kitchen")]
    [InlineData("  Aurora X5 Smartphone ", "aurora-x5-smartphone")]
    [InlineData("Café Crème", "caf-cr-me")]
    [InlineData("!!!", "item")]
    public void From_produces_url_safe_slugs(string input, string expected) =>
        Assert.Equal(expected, Slug.From(input));
}
