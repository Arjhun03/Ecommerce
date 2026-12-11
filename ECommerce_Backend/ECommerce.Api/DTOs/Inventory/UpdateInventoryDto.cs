using System.ComponentModel.DataAnnotations;

namespace ECommerce.Api.DTOs.Inventory;

public class UpdateInventoryDto
{
    [Range(0, int.MaxValue, ErrorMessage = "Stock quantity cannot be negative.")]
    public int StockQuantity { get; set; }

    [Range(0, int.MaxValue, ErrorMessage = "Reorder level cannot be negative.")]
    public int ReorderLevel { get; set; }
}
