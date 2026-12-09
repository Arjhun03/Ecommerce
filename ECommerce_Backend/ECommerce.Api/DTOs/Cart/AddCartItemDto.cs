using System.ComponentModel.DataAnnotations;

namespace ECommerce.Api.DTOs.Cart;

public class AddCartItemDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Product ID must be greater than zero.")]
    public int ProductId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Quantity must be at least 1.")]
    public int Quantity { get; set; } = 1;
}
