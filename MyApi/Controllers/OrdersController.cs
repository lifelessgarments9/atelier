using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyApi.Models;
using MyApi.Models.DTOs;
using Npgsql;

namespace MyApi.Controllers;

[ApiController]
[Authorize]
public sealed class OrdersController(AtelierContext db) : ControllerBase
{
    private static readonly IReadOnlyDictionary<string, string> NextStatus = new Dictionary<string, string>
    {
        ["New"] = "InProgress",
        ["InProgress"] = "Ready",
        ["Ready"] = "Issued"
    };

    [HttpGet("api/me/orders")]
    public async Task<IActionResult> Mine([FromQuery] int beforeId = int.MaxValue, CancellationToken ct = default)
    {
        if (!TryUserId(out var userId))
            return Unauthorized();

        return Ok((await db.Orders.AsNoTracking().Where(o => o.UserId == userId && o.Id < beforeId)
            .OrderByDescending(o => o.Id).Take(100).ToListAsync(ct)).Select(ToDto));
    }

    [HttpGet("api/orders"), Authorize(Roles = "Admin")]
    public async Task<IActionResult> List([FromQuery] int beforeId = int.MaxValue, CancellationToken ct = default) =>
        Ok((await db.Orders.AsNoTracking().Where(o => o.Id < beforeId)
            .OrderByDescending(o => o.Id).Take(100).ToListAsync(ct)).Select(ToDto));

    [HttpPost("api/orders")]
    public async Task<IActionResult> Create(CreateOrderDto request, CancellationToken ct)
    {
        if (!TryUserId(out var userId))
            return Unauthorized();
        if (request.RequestId == Guid.Empty || request.ServiceIds.Length != request.ServiceIds.Distinct().Count() ||
            request.ServiceIds.Any(id => id <= 0))
            return BadRequest(new { message = "Проверьте выбранные услуги и идентификатор заявки." });

        var previousOrder = await FindRequest(userId, request.RequestId, ct);
        if (previousOrder is not null)
            return Ok(ToDto(previousOrder));

        var services = await db.Services.AsNoTracking().Where(s => request.ServiceIds.Contains(s.Id))
            .OrderBy(s => s.Id).ToListAsync(ct);
        if (services.Count != request.ServiceIds.Length || services.Any(service => service.Price <= 0))
            return BadRequest(new { message = "Одна из выбранных услуг больше недоступна." });

        var user = await db.Users.SingleOrDefaultAsync(u => u.Id == userId && u.IsActive, ct);
        if (user is null)
            return Unauthorized();

        var now = DateTime.UtcNow;
        user.FirstName = request.FirstName.Trim();
        user.LastName = request.LastName?.Trim();
        user.Phone = request.Phone;
        user.UpdatedAt = now;
        var order = new Order
        {
            RequestId = request.RequestId,
            UserId = user.Id,
            TgUsername = user.Username,
            CustomerName = string.Join(" ", new[] { user.FirstName, user.LastName }.Where(s => !string.IsNullOrEmpty(s))),
            Phone = request.Phone,
            ServiceIds = services.Select(s => s.Id).ToList(),
            ServiceNames = services.Select(s => s.Name).ToList(),
            TotalPrice = services.Sum(s => s.Price),
            CreatedAt = now,
            UpdatedAt = now
        };
        db.Orders.Add(order);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "ux_orders_request" })
        {
            var duplicate = await FindRequest(userId, request.RequestId, ct);
            if (duplicate is null)
                throw;
            return Ok(ToDto(duplicate));
        }

        return StatusCode(StatusCodes.Status201Created, ToDto(order));
    }

    [HttpPatch("api/orders/{id:int}/status"), Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateStatus(int id, UpdateOrderStatusDto request, CancellationToken ct)
    {
        var order = await db.Orders.SingleOrDefaultAsync(o => o.Id == id, ct);
        if (order is null)
            return NotFound();
        if (request.Status == order.Status)
            return Ok(ToDto(order));
        if (!NextStatus.TryGetValue(order.Status, out var next) || next != request.Status)
            return Conflict(new { message = "Этот переход статуса недоступен." });

        order.Status = next;
        order.UpdatedAt = DateTime.UtcNow;
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict(new { message = "Статус уже изменён. Обновите список заказов." });
        }
        return Ok(ToDto(order));
    }

    private bool TryUserId(out int id) => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out id);

    private Task<Order?> FindRequest(int userId, Guid requestId, CancellationToken ct) =>
        db.Orders.AsNoTracking().SingleOrDefaultAsync(o => o.UserId == userId && o.RequestId == requestId, ct);

    private static OrderDto ToDto(Order order) => new(order.Id, order.CustomerName, order.Phone, order.ServiceIds,
        order.ServiceNames, order.TotalPrice, order.Status, order.CreatedAt, order.UpdatedAt);
}
