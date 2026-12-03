using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyApi.Controllers;
using MyApi.Models;
using MyApi.Models.DTOs;

namespace Backend.Tests;

public sealed class OrderControllerTests
{
    [Fact]
    public async Task OrderUsesCatalogPriceAndSessionOwnerAndRetriesSafely()
    {
        await using var db = CreateContext();
        db.Users.Add(new User { Id = 1, Username = "client" });
        db.Services.Add(new Service { Id = 10, Name = "Подгонка одежды", Price = 1500m });
        await db.SaveChangesAsync();

        var controller = CreateController(db, 1);
        var request = new CreateOrderDto
        {
            FirstName = "Анна", Phone = "+79990001122", ServiceIds = [10], RequestId = Guid.NewGuid()
        };
        var first = Assert.IsType<ObjectResult>(await controller.Create(request, default));
        Assert.Equal(201, first.StatusCode);
        Assert.IsType<OkObjectResult>(await controller.Create(request, default));
        var order = Assert.Single(db.Orders);
        Assert.Equal(1, order.UserId);
        Assert.Equal(1500m, order.TotalPrice);
        Assert.Equal("New", order.Status);
        Assert.Equal("Подгонка одежды", Assert.Single(order.ServiceNames));
        Assert.Equal("Анна", Assert.Single(db.Users).FirstName);
    }

    [Fact]
    public async Task MineReturnsOnlyOrdersOwnedByTheCaller()
    {
        await using var db = CreateContext();
        db.Orders.AddRange(new Order { Id = 1, UserId = 1 }, new Order { Id = 2, UserId = 2 });
        await db.SaveChangesAsync();
        var result = Assert.IsType<OkObjectResult>(await CreateController(db, 1).Mine());
        var orders = Assert.IsAssignableFrom<IEnumerable<OrderDto>>(result.Value);
        Assert.Equal(1, Assert.Single(orders).Id);
    }

    [Fact]
    public async Task StatusOnlyMovesToTheNextStage()
    {
        await using var db = CreateContext();
        db.Orders.Add(new Order { Id = 1, UserId = 1 });
        await db.SaveChangesAsync();
        var controller = CreateController(db, 1);
        Assert.IsType<ConflictObjectResult>(await controller.UpdateStatus(1, new("Issued"), default));
        Assert.IsType<OkObjectResult>(await controller.UpdateStatus(1, new("InProgress"), default));
    }

    private static AtelierContext CreateContext() => new(new DbContextOptionsBuilder<AtelierContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private static OrdersController CreateController(AtelierContext db, int userId) => new(db)
    {
        ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity([new(ClaimTypes.NameIdentifier, userId.ToString())], "Test"))
            }
        }
    };
}
