using MarketNest.Application.Admin;
using MarketNest.Application.Carts;
using MarketNest.Application.Catalog;
using MarketNest.Application.Orders;
using MarketNest.Application.Sellers;
using Microsoft.Extensions.DependencyInjection;

namespace MarketNest.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services) =>
        services
            .AddScoped<CatalogService>()
            .AddScoped<CartService>()
            .AddScoped<OrderService>()
            .AddScoped<SellerService>()
            .AddScoped<AdminService>();
}
