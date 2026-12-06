using ECommerce.Api.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public HealthController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> GetHealth()
    {
        var databaseConnected = await _context.Database
            .CanConnectAsync();

        if (!databaseConnected)
        {
            return StatusCode(503, new
            {
                status = "Unhealthy",
                database = "Disconnected"
            });
        }

        return Ok(new
        {
            status = "Healthy",
            database = "Connected",
            message = "E-Commerce API is running."
        });
    }
}