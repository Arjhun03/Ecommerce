namespace ECommerce.Api.DTOs.Dashboard;

public class OrderStatusBreakdownDto
{
    public string Status { get; set; } = string.Empty;

    public int OrderCount { get; set; }

    public decimal TotalAmount { get; set; }
}
