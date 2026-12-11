using System.ComponentModel.DataAnnotations;

namespace ECommerce.Api.DTOs.Inventory;

public class AdjustStockDto
{
    [Required]
    public int QuantityChange { get; set; }

    [StringLength(200)]
    public string? Reason { get; set; }
}
