using MarketNest.Application;
using MarketNest.Application.Carts;
using MarketNest.Application.Catalog;
using MarketNest.Application.Orders;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MarketNest.Api.Controllers;

[ApiController]
[Route("api")]
public class CatalogController(CatalogService catalog) : ControllerBase
{
    [HttpGet("categories")]
    public Task<List<CategoryDto>> Categories(CancellationToken ct) => catalog.GetCategoryTreeAsync(ct);

    [HttpGet("products")]
    public Task<PagedResult<ProductListItemDto>> Products([FromQuery] ProductQuery query, CancellationToken ct) =>
        catalog.SearchAsync(query, ct);

    [HttpGet("products/{slug}")]
    public Task<ProductDetailDto> Product(string slug, CancellationToken ct) => catalog.GetBySlugAsync(slug, ct);
}

[ApiController]
[Authorize]
[Route("api/cart")]
public class CartController(CartService cart, ICurrentUser user) : ControllerBase
{
    [HttpGet]
    public Task<CartDto> Get(CancellationToken ct) => cart.GetAsync(user.Id, ct);

    [HttpPost("items")]
    public Task<CartDto> Add(AddCartItemRequest request, CancellationToken ct) => cart.AddItemAsync(user.Id, request, ct);

    [HttpPut("items/{itemId:guid}")]
    public Task<CartDto> Update(Guid itemId, UpdateCartItemRequest request, CancellationToken ct) =>
        cart.UpdateItemAsync(user.Id, itemId, request, ct);

    [HttpDelete("items/{itemId:guid}")]
    public Task<CartDto> Remove(Guid itemId, CancellationToken ct) => cart.RemoveItemAsync(user.Id, itemId, ct);
}

[ApiController]
[Authorize]
[Route("api")]
public class OrdersController(OrderService orders, ICurrentUser user) : ControllerBase
{
    [HttpPost("checkout")]
    public Task<OrderDto> Checkout(CheckoutRequest request, CancellationToken ct) =>
        orders.CheckoutAsync(user.Id, request, ct);

    [HttpGet("orders")]
    public Task<PagedResult<OrderSummaryDto>> List(CancellationToken ct, int page = 1, int pageSize = 10) =>
        orders.ListAsync(user.Id, page, pageSize, ct);

    [HttpGet("orders/{id:guid}")]
    public Task<OrderDto> Get(Guid id, CancellationToken ct) => orders.GetAsync(user.Id, id, ct);

    [HttpPost("orders/{id:guid}/cancel")]
    public Task<OrderDto> Cancel(Guid id, CancellationToken ct) => orders.CancelAsync(user.Id, id, ct);
}
