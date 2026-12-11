namespace ECommerce.Api.DTOs.Dashboard;

public class CategorySalesDto
{
    public int CategoryId { get; set; }

    public string CategoryName { get; set; } = string.Empty;

    public int UnitsSold { get; set; }

    public decimal TotalRevenue { get; set; }
}
