using System.ComponentModel.DataAnnotations;

namespace ECommerce.Api.DTOs.Products;

public class CreateProductDto
{
    [Required(ErrorMessage = "Product name is required.")]
    [StringLength(150, MinimumLength = 2)]
    public string ProductName { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }

    [Range(typeof(decimal), "0.01", "999999999",
        ErrorMessage = "Price must be greater than zero.")]
    public decimal Price { get; set; }

    [Url(ErrorMessage = "Enter a valid image URL.")]
    public string? ImageUrl { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Select a valid category.")]
    public int CategoryId { get; set; }

    public bool IsActive { get; set; } = true;

    [Range(0, int.MaxValue, ErrorMessage = "Stock quantity cannot be negative.")]
    public int? StockQuantity { get; set; }
}