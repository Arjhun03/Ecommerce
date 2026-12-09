using ECommerce.Api.DTOs.Products;
using ECommerce.Api.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly IProductService _productService;

    public ProductsController(IProductService productService)
    {
        _productService = productService;
    }

    // GET: api/products
    // GET: api/products?categoryId=1
    // GET: api/products?search=phone&minPrice=100&maxPrice=1000&pageNumber=1&pageSize=10&sortBy=price&sortOrder=asc
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] ProductQueryDto query)
    {
        var hasCatalogQuery =
            !string.IsNullOrWhiteSpace(query.Search) ||
            query.MinPrice.HasValue ||
            query.MaxPrice.HasValue ||
            query.PageNumber.HasValue ||
            query.PageSize.HasValue ||
            !string.IsNullOrWhiteSpace(query.SortBy) ||
            !string.IsNullOrWhiteSpace(query.SortOrder) ||
            query.ActiveOnly.HasValue;

        if (!hasCatalogQuery)
        {
            if (query.CategoryId.HasValue && query.CategoryId.Value <= 0)
            {
                return BadRequest("Category ID must be greater than zero.");
            }

            var products = await _productService.GetAllAsync(query.CategoryId);

            return Ok(products);
        }

        try
        {
            var pagedProducts = await _productService.GetPagedAsync(query);

            return Ok(pagedProducts);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // GET: api/products/catalog
    [HttpGet("catalog")]
    public async Task<IActionResult> GetCatalog([FromQuery] ProductQueryDto query)
    {
        try
        {
            var pagedProducts = await _productService.GetPagedAsync(query);

            return Ok(pagedProducts);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // GET: api/products/1
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        if (id <= 0)
        {
            return BadRequest("Invalid product ID.");
        }

        var product = await _productService.GetByIdAsync(id);

        if (product == null)
        {
            return NotFound("Product not found.");
        }

        return Ok(product);
    }

    // POST: api/products
    [HttpPost]
    public async Task<IActionResult> Create(CreateProductDto dto)
    {
        try
        {
            var product = await _productService.CreateAsync(dto);

            return CreatedAtAction(
                nameof(GetById),
                new { id = product.ProductId },
                product);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    // PUT: api/products/1
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, UpdateProductDto dto)
    {
        if (id <= 0)
        {
            return BadRequest("Invalid product ID.");
        }

        try
        {
            var product = await _productService.UpdateAsync(id, dto);

            if (product == null)
            {
                return NotFound("Product not found.");
            }

            return Ok(product);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    // DELETE: api/products/1
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        if (id <= 0)
        {
            return BadRequest("Invalid product ID.");
        }

        var deleted = await _productService.DeleteAsync(id);

        if (!deleted)
        {
            return NotFound("Product not found.");
        }

        return NoContent();
    }
}