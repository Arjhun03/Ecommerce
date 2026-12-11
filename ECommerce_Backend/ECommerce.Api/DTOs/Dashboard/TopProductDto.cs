namespace ECommerce.Api.DTOs.Dashboard;

public class TopProductDto
{
    public int ProductId { get; set; }

    public string ProductName { get; set; } = string.Empty;

    public int UnitsSold { get; set; }

    public decimal TotalRevenue { get; set; }
}
