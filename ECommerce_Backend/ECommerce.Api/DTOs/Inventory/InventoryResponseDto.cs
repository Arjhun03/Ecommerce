namespace ECommerce.Api.DTOs.Inventory;

public class InventoryResponseDto
{
    public int InventoryId { get; set; }

    public int ProductId { get; set; }

    public string ProductName { get; set; } = string.Empty;

    public int CategoryId { get; set; }

    public string CategoryName { get; set; } = string.Empty;

    public decimal Price { get; set; }

    public bool IsProductActive { get; set; }

    public int StockQuantity { get; set; }

    public int ReorderLevel { get; set; }

    public bool IsLowStock { get; set; }

    public bool IsOutOfStock { get; set; }

    public DateTime LastUpdated { get; set; }
}
