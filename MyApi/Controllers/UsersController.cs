using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyApi.Models;

namespace MyApi.Controllers;

[ApiController]
[Authorize]
[Route("api/me")]
public sealed class UsersController(AtelierContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetProfile(CancellationToken ct)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            return Unauthorized();

        var profile = await db.Users.AsNoTracking().Where(u => u.Id == userId && u.IsActive)
            .Select(u => new { u.Username, u.FirstName, u.LastName, u.Phone, CanManageOrders = u.Role == "Admin" })
            .SingleOrDefaultAsync(ct);
        return profile is null ? Unauthorized() : Ok(profile);
    }
}
