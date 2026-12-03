using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyApi.Controllers;
using MyApi.Models;

namespace Backend.Tests;

public sealed class UsersControllerTests
{
    [Fact]
    public async Task AnonymousCallerCannotReadProfile()
    {
        await using var db = new AtelierContext(new DbContextOptionsBuilder<AtelierContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var controller = new UsersController(db)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };

        Assert.IsType<UnauthorizedResult>(await controller.GetProfile(default));
    }

    [Fact]
    public async Task ProfileResponseDoesNotIncludePasswordHashOrRole()
    {
        await using var db = new AtelierContext(new DbContextOptionsBuilder<AtelierContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        db.Users.Add(new User { Id = 1, Username = "client", PasswordHash = "stored-hash" });
        await db.SaveChangesAsync();
        var controller = new UsersController(db)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity([new(ClaimTypes.NameIdentifier, "1")], "Test"))
                }
            }
        };

        var response = Assert.IsType<OkObjectResult>(await controller.GetProfile(default));
        Assert.Null(response.Value!.GetType().GetProperty("PasswordHash"));
        Assert.Null(response.Value.GetType().GetProperty("Role"));
    }
}
