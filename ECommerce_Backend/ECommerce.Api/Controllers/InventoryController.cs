using ECommerce.Api.DTOs.Inventory;
using ECommerce.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class InventoryController : ControllerBase
{
    private readonly IInventoryService _inventoryService;

    public InventoryController(IInventoryService inventoryService)
    {
        _inventoryService = inventoryService;
    }

    // GET: api/inventory?lowStockOnly=true
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] bool lowStockOnly = false)
    {
        var items = await _inventoryService.GetAllAsync(lowStockOnly);
        return Ok(items);
    }

    // GET: api/inventory/product/1
    [HttpGet("product/{productId:int}")]
    public async Task<IActionResult> GetByProductId(int productId)
    {
        if (productId <= 0)
        {
            return BadRequest(new { message = "Invalid product ID." });
        }

        try
        {
            var item = await _inventoryService.GetByProductIdAsync(productId);
            return Ok(item);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // PUT: api/inventory/product/1
    [HttpPut("product/{productId:int}")]
    public async Task<IActionResult> UpdateInventory(int productId, UpdateInventoryDto dto)
    {
        if (productId <= 0)
        {
            return BadRequest(new { message = "Invalid product ID." });
        }

        try
        {
            var updated = await _inventoryService.UpdateInventoryAsync(productId, dto);
            return Ok(updated);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // PATCH: api/inventory/product/1/adjust
    [HttpPatch("product/{productId:int}/adjust")]
    public async Task<IActionResult> AdjustStock(int productId, AdjustStockDto dto)
    {
        if (productId <= 0)
        {
            return BadRequest(new { message = "Invalid product ID." });
        }

        try
        {
            var updated = await _inventoryService.AdjustStockAsync(productId, dto);
            return Ok(updated);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
