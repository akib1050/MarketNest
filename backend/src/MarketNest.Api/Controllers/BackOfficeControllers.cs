using MarketNest.Application;
using MarketNest.Application.Admin;
using MarketNest.Application.Orders;
using MarketNest.Application.Sellers;
using MarketNest.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MarketNest.Api.Controllers;

/// <summary>
/// Any signed-in user can apply and check their application. Everything else needs an approved
/// seller profile, which <see cref="SellerService"/> checks against the database on every call,
/// so a suspension takes effect immediately rather than when the access token expires.
/// </summary>
[ApiController]
[Authorize]
[Route("api/seller")]
public class SellerController(SellerService sellers, ICurrentUser user) : ControllerBase
{
    [HttpGet("profile")]
    public async Task<ActionResult<SellerProfileDto>> Profile(CancellationToken ct) =>
        await sellers.GetProfileAsync(user.Id, ct) is { } profile ? profile : NoContent();

    [HttpPost("apply")]
    public Task<SellerProfileDto> Apply(SellerApplicationRequest request, CancellationToken ct) =>
        sellers.ApplyAsync(user.Id, request, ct);

    [HttpGet("dashboard")]
    public Task<SellerDashboardDto> Dashboard(CancellationToken ct) => sellers.GetDashboardAsync(user.Id, ct);

    [HttpGet("products")]
    public Task<List<SellerProductDto>> Products(CancellationToken ct) => sellers.ListProductsAsync(user.Id, ct);

    [HttpGet("products/{id:guid}")]
    public Task<SellerProductDto> Product(Guid id, CancellationToken ct) => sellers.GetProductAsync(user.Id, id, ct);

    [HttpPost("products")]
    public Task<SellerProductDto> CreateProduct(ProductUpsertRequest request, CancellationToken ct) =>
        sellers.CreateProductAsync(user.Id, request, ct);

    [HttpPut("products/{id:guid}")]
    public Task<SellerProductDto> UpdateProduct(Guid id, ProductUpsertRequest request, CancellationToken ct) =>
        sellers.UpdateProductAsync(user.Id, id, request, ct);

    [HttpDelete("products/{id:guid}")]
    public async Task<IActionResult> ArchiveProduct(Guid id, CancellationToken ct)
    {
        await sellers.ArchiveProductAsync(user.Id, id, ct);
        return NoContent();
    }

    [HttpGet("orders")]
    public Task<PagedResult<SellerOrderDetailDto>> Orders(
        CancellationToken ct, OrderStatus? status = null, int page = 1, int pageSize = 20) =>
        sellers.ListOrdersAsync(user.Id, status, page, pageSize, ct);

    [HttpPost("orders/{id:guid}/process")]
    public Task<SellerOrderDetailDto> Process(Guid id, CancellationToken ct) => sellers.StartProcessingAsync(user.Id, id, ct);

    [HttpPost("orders/{id:guid}/ship")]
    public Task<SellerOrderDetailDto> Ship(Guid id, ShipRequest request, CancellationToken ct) =>
        sellers.ShipAsync(user.Id, id, request, ct);

    [HttpPost("orders/{id:guid}/deliver")]
    public Task<SellerOrderDetailDto> Deliver(Guid id, CancellationToken ct) => sellers.DeliverAsync(user.Id, id, ct);
}

[ApiController]
[Authorize(Roles = Roles.Admin)]
[Route("api/admin")]
public class AdminController(AdminService admin, IIdentityService identity) : ControllerBase
{
    [HttpGet("stats")]
    public Task<AdminStatsDto> Stats(CancellationToken ct) => admin.GetStatsAsync(ct);

    [HttpGet("users")]
    public Task<PagedResult<UserListItemDto>> Users(CancellationToken ct, string? search = null, int page = 1, int pageSize = 25) =>
        identity.GetUsersAsync(search, page, pageSize, ct);

    [HttpPost("users/{id:guid}/suspend")]
    public async Task<IActionResult> Suspend(Guid id)
    {
        await identity.SetSuspendedAsync(id, true);
        return NoContent();
    }

    [HttpPost("users/{id:guid}/unsuspend")]
    public async Task<IActionResult> Unsuspend(Guid id)
    {
        await identity.SetSuspendedAsync(id, false);
        return NoContent();
    }

    [HttpGet("sellers")]
    public Task<List<AdminSellerDto>> Sellers(CancellationToken ct, SellerStatus? status = null) =>
        admin.ListSellersAsync(status, ct);

    [HttpPut("sellers/{id:guid}/status")]
    public Task<SellerProfileDto> SetSellerStatus(Guid id, SetSellerStatusRequest request, CancellationToken ct) =>
        admin.SetSellerStatusAsync(id, request.Status, ct);

    [HttpPost("categories")]
    public async Task<IActionResult> CreateCategory(CategoryUpsertRequest request, CancellationToken ct) =>
        Ok(new { id = await admin.CreateCategoryAsync(request, ct) });

    [HttpDelete("categories/{id:guid}")]
    public async Task<IActionResult> DeleteCategory(Guid id, CancellationToken ct)
    {
        await admin.DeleteCategoryAsync(id, ct);
        return NoContent();
    }

    [HttpGet("orders")]
    public Task<PagedResult<AdminOrderDto>> Orders(CancellationToken ct, OrderStatus? status = null, int page = 1, int pageSize = 20) =>
        admin.ListOrdersAsync(status, page, pageSize, ct);

    [HttpGet("orders/{id:guid}")]
    public Task<OrderDto> Order(Guid id, CancellationToken ct) => admin.GetOrderAsync(id, ct);
}
