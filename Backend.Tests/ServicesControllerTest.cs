using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyApi.Controllers;
using MyApi.Models;

namespace Backend.Tests;

public sealed class ServicesControllerTest
{
    [Fact]
    public async Task PublicCatalogReturnsSavedServices()
    {
        await using var db = new AtelierContext(new DbContextOptionsBuilder<AtelierContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var controller = new ServicesController(db);
        var service = new Service { Name = "Ремонт одежды", Price = 1500m };
        Assert.IsType<CreatedAtActionResult>(await controller.Create(service, default));

        var result = Assert.IsType<OkObjectResult>(await controller.GetAll(default));
        Assert.Equal(1500m, Assert.Single(Assert.IsAssignableFrom<IEnumerable<Service>>(result.Value)).Price);
    }
}
