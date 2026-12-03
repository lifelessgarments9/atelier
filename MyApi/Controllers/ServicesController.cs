using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyApi.Models;

namespace MyApi.Controllers;

[ApiController]
[Route("api/services")]
public sealed class ServicesController(AtelierContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct) =>
        Ok(await db.Services.AsNoTracking().OrderBy(s => s.Id).ToListAsync(ct));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id, CancellationToken ct)
    {
        var service = await db.Services.AsNoTracking().SingleOrDefaultAsync(s => s.Id == id, ct);
        return service is null ? NotFound() : Ok(service);
    }

    [HttpPost, Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create(Service request, CancellationToken ct)
    {
        request.Id = 0;
        db.Services.Add(request);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(GetById), new { id = request.Id }, request);
    }

    [HttpPut("{id:int}"), Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(int id, Service request, CancellationToken ct)
    {
        var service = await db.Services.FindAsync([id], ct);
        if (service is null)
            return NotFound();

        service.Name = request.Name;
        service.Price = request.Price;
        service.Description = request.Description;
        service.ModelFile = request.ModelFile;
        service.PreviewFile = request.PreviewFile;
        await db.SaveChangesAsync(ct);
        return Ok(service);
    }
}
