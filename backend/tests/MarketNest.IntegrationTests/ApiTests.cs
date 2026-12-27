using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using MarketNest.Application;
using MarketNest.Application.Auth;
using MarketNest.Application.Carts;
using MarketNest.Application.Catalog;
using MarketNest.Application.Orders;
using MarketNest.Application.Sellers;
using MarketNest.Domain;
using MarketNest.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace MarketNest.IntegrationTests;

/// <summary>Runs the real API against a throwaway LocalDB database, rebuilt and seeded once per test run.</summary>
public class ApiFactory : WebApplicationFactory<Program>
{
    private const string ConnectionString =
        @"Server=(localdb)\MSSQLLocalDB;Database=MarketNest_IntegrationTests;Trusted_Connection=True;TrustServerCertificate=True";

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public ApiFactory()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(ConnectionString).Options;
        using var db = new AppDbContext(options);
        db.Database.EnsureDeleted();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration(config => config.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Default"] = ConnectionString,
            ["Database:MigrateOnStartup"] = "true",
            ["Database:SeedDemoData"] = "true",
            ["RateLimits:AuthPerMinute"] = "10000",
        }));
    }

    public async Task<HttpClient> SignedInClientAsync(string email)
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, DbSeeder.DemoPassword));
        response.EnsureSuccessStatusCode();
        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>(Json);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.AccessToken);
        return client;
    }

    public async Task<HttpClient> NewCustomerClientAsync()
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest($"user-{Guid.NewGuid():N}@example.com", "Sup3rSecret", "Test User"));
        response.EnsureSuccessStatusCode();
        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>(Json);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.AccessToken);
        return client;
    }
}

public class ApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static readonly AddressDto Address =
        new("Test User", "1 Market Street", null, "Dhaka", "1207", "Bangladesh", "+8801000000000");

    private static Task<T?> Read<T>(HttpResponseMessage response) =>
        response.Content.ReadFromJsonAsync<T>(ApiFactory.Json);

    [Fact]
    public async Task Catalogue_is_public_and_searchable()
    {
        var client = factory.CreateClient();

        var all = await client.GetFromJsonAsync<PagedResult<ProductListItemDto>>("/api/products?pageSize=48", ApiFactory.Json);
        Assert.Equal(14, all!.TotalCount);

        var phones = await client.GetFromJsonAsync<PagedResult<ProductListItemDto>>("/api/products?search=phone", ApiFactory.Json);
        Assert.Contains(phones!.Items, p => p.Slug == "aurora-x5-smartphone");
        Assert.DoesNotContain(phones.Items, p => p.Slug == "classic-oxford-shirt");

        // A parent category includes its subcategories.
        var electronics = await client.GetFromJsonAsync<PagedResult<ProductListItemDto>>(
            "/api/products?category=electronics&sort=price_asc", ApiFactory.Json);
        Assert.Equal(6, electronics!.TotalCount);
        Assert.Equal(electronics.Items.Select(p => p.Price).Order(), electronics.Items.Select(p => p.Price));

        var cheap = await client.GetFromJsonAsync<PagedResult<ProductListItemDto>>("/api/products?maxPrice=80", ApiFactory.Json);
        Assert.All(cheap!.Items, p => Assert.True(p.Price <= 80));
        Assert.NotEmpty(cheap.Items);

        var detail = await client.GetFromJsonAsync<ProductDetailDto>("/api/products/aurora-x5-smartphone", ApiFactory.Json);
        Assert.Equal(3, detail!.Variants.Count);

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/products/does-not-exist")).StatusCode);
    }

    [Fact]
    public async Task Cart_and_orders_require_sign_in()
    {
        var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/cart")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/orders")).StatusCode);
    }

    [Fact]
    public async Task Login_rejects_a_wrong_password()
    {
        var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("customer@marketnest.dev", "wrong-password"));
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Refresh_token_rotates_and_the_old_one_stops_working()
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        var login = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("customer@marketnest.dev", DbSeeder.DemoPassword));
        var cookie = login.Headers.GetValues("Set-Cookie").Single().Split(';')[0];
        Assert.StartsWith("mn_refresh=", cookie);

        async Task<HttpResponseMessage> RefreshWith(string cookieValue)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh");
            request.Headers.Add("Cookie", cookieValue);
            return await client.SendAsync(request);
        }

        var first = await RefreshWith(cookie);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        var rotated = first.Headers.GetValues("Set-Cookie").Single().Split(';')[0];
        Assert.NotEqual(cookie, rotated);

        // Replaying the old token fails, and as a theft precaution also kills the session it spawned.
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshWith(cookie)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshWith(rotated)).StatusCode);
    }

    [Fact]
    public async Task Customer_can_buy_from_two_sellers_and_the_seller_can_fulfil()
    {
        var customer = await factory.NewCustomerClientAsync();
        var buds = await customer.GetFromJsonAsync<ProductDetailDto>("/api/products/echobuds-wireless-earbuds", ApiFactory.Json);
        var kit = await customer.GetFromJsonAsync<ProductDetailDto>("/api/products/pour-over-coffee-kit", ApiFactory.Json);
        var budsVariant = buds!.Variants[0];

        await customer.PostAsJsonAsync("/api/cart/items", new AddCartItemRequest(budsVariant.Id, 2));
        var cartResponse = await customer.PostAsJsonAsync("/api/cart/items", new AddCartItemRequest(kit!.Variants[0].Id, 1));
        var cart = await Read<CartDto>(cartResponse);
        Assert.Equal(3, cart!.ItemCount);
        Assert.Equal(2 * 129m + 79m, cart.Subtotal);

        var checkout = await customer.PostAsJsonAsync("/api/checkout", new CheckoutRequest(Address));
        Assert.Equal(HttpStatusCode.OK, checkout.StatusCode);
        var order = await Read<OrderDto>(checkout);
        Assert.Equal(OrderStatus.Paid, order!.Status);
        Assert.Equal(337m, order.Total);
        Assert.Equal(2, order.SellerOrders.Count);

        // Stock went down and the cart is empty.
        var budsAfter = await customer.GetFromJsonAsync<ProductDetailDto>("/api/products/echobuds-wireless-earbuds", ApiFactory.Json);
        Assert.Equal(budsVariant.Stock - 2, budsAfter!.Variants.Single(v => v.Id == budsVariant.Id).Stock);
        Assert.Equal(0, (await customer.GetFromJsonAsync<CartDto>("/api/cart", ApiFactory.Json))!.ItemCount);

        // The seller sees only their part and moves it through fulfilment.
        var seller = await factory.SignedInClientAsync("seller@marketnest.dev");
        var sellerOrders = await seller.GetFromJsonAsync<PagedResult<SellerOrderDetailDto>>("/api/seller/orders", ApiFactory.Json);
        var mine = sellerOrders!.Items.Single(o => o.OrderNumber == order.OrderNumber);
        Assert.Equal(258m, mine.Subtotal);

        Assert.Equal(HttpStatusCode.BadRequest,
            (await seller.PostAsJsonAsync($"/api/seller/orders/{mine.Id}/ship", new ShipRequest("TRACK-1"))).StatusCode);
        (await seller.PostAsync($"/api/seller/orders/{mine.Id}/process", null)).EnsureSuccessStatusCode();
        (await seller.PostAsJsonAsync($"/api/seller/orders/{mine.Id}/ship", new ShipRequest("TRACK-1"))).EnsureSuccessStatusCode();

        var afterShip = await customer.GetFromJsonAsync<OrderDto>($"/api/orders/{order.Id}", ApiFactory.Json);
        Assert.Equal(OrderStatus.Processing, afterShip!.Status); // the other seller has not shipped yet
        Assert.Equal("TRACK-1", afterShip.SellerOrders.Single(s => s.Id == mine.Id).TrackingNumber);

        // Too late to cancel now.
        Assert.Equal(HttpStatusCode.BadRequest, (await customer.PostAsync($"/api/orders/{order.Id}/cancel", null)).StatusCode);

        // Another customer cannot read this order.
        var stranger = await factory.NewCustomerClientAsync();
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync($"/api/orders/{order.Id}")).StatusCode);
    }

    [Fact]
    public async Task Cancelling_a_paid_order_puts_the_stock_back()
    {
        var customer = await factory.NewCustomerClientAsync();
        var before = await customer.GetFromJsonAsync<ProductDetailDto>("/api/products/trailhead-30l-backpack", ApiFactory.Json);
        var variant = before!.Variants[0];

        await customer.PostAsJsonAsync("/api/cart/items", new AddCartItemRequest(variant.Id, 4));
        var order = await Read<OrderDto>(await customer.PostAsJsonAsync("/api/checkout", new CheckoutRequest(Address)));

        var cancelled = await Read<OrderDto>(await customer.PostAsync($"/api/orders/{order!.Id}/cancel", null));
        Assert.Equal(OrderStatus.Cancelled, cancelled!.Status);

        var after = await customer.GetFromJsonAsync<ProductDetailDto>("/api/products/trailhead-30l-backpack", ApiFactory.Json);
        Assert.Equal(variant.Stock, after!.Variants.Single(v => v.Id == variant.Id).Stock);
    }

    [Fact]
    public async Task Cart_refuses_more_than_is_in_stock()
    {
        var customer = await factory.NewCustomerClientAsync();
        var soldOut = await customer.GetFromJsonAsync<ProductDetailDto>("/api/products/studioone-over-ear-headphones", ApiFactory.Json);
        var response = await customer.PostAsJsonAsync("/api/cart/items", new AddCartItemRequest(soldOut!.Variants[0].Id, 1));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Seller_area_is_closed_to_customers_and_sellers_cannot_touch_each_others_products()
    {
        var customer = await factory.NewCustomerClientAsync();
        Assert.Equal(HttpStatusCode.Forbidden, (await customer.GetAsync("/api/seller/products")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await customer.GetAsync("/api/admin/stats")).StatusCode);

        var tech = await factory.SignedInClientAsync("seller@marketnest.dev");
        var thread = await factory.SignedInClientAsync("seller2@marketnest.dev");
        var techProduct = (await tech.GetFromJsonAsync<List<SellerProductDto>>("/api/seller/products", ApiFactory.Json))![0];

        Assert.Equal(HttpStatusCode.NotFound, (await thread.GetAsync($"/api/seller/products/{techProduct.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await thread.DeleteAsync($"/api/seller/products/{techProduct.Id}")).StatusCode);
    }

    [Fact]
    public async Task New_seller_must_be_approved_by_an_admin_before_listing_products()
    {
        var applicant = await factory.NewCustomerClientAsync();
        var storeName = $"Store {Guid.NewGuid():N}"[..20];
        var applied = await Read<SellerProfileDto>(
            await applicant.PostAsJsonAsync("/api/seller/apply", new SellerApplicationRequest(storeName, null)));
        Assert.Equal(SellerStatus.Pending, applied!.Status);
        Assert.Equal(HttpStatusCode.Forbidden, (await applicant.GetAsync("/api/seller/products")).StatusCode);

        var admin = await factory.SignedInClientAsync("admin@marketnest.dev");
        (await admin.PutAsJsonAsync($"/api/admin/sellers/{applied.Id}/status", new { status = "Approved" })).EnsureSuccessStatusCode();

        var categories = await applicant.GetFromJsonAsync<List<CategoryDto>>("/api/categories", ApiFactory.Json);
        var create = await applicant.PostAsJsonAsync("/api/seller/products", new ProductUpsertRequest(
            "Hand-Thrown Mug", "A mug.", null, categories![0].Id, ProductStatus.Active,
            [new VariantInput(null, "MUG-1", "Blue", 24m, 10)], ["https://picsum.photos/seed/mug/800/800"]),
            ApiFactory.Json);
        Assert.Equal(HttpStatusCode.OK, create.StatusCode);
        var product = await Read<SellerProductDto>(create);

        // Listed publicly, then gone once archived.
        Assert.Equal(HttpStatusCode.OK, (await applicant.GetAsync($"/api/products/{product!.Slug}")).StatusCode);
        (await applicant.DeleteAsync($"/api/seller/products/{product.Id}")).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.NotFound, (await applicant.GetAsync($"/api/products/{product.Slug}")).StatusCode);
    }
}
