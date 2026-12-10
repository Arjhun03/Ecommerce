namespace ECommerce.Api.DTOs.Orders;

public class OrderResponseDto
{
    public int OrderId { get; set; }

    public int UserId { get; set; }

    public string CustomerName { get; set; } = string.Empty;

    public DateTime OrderDate { get; set; }

    public decimal TotalAmount { get; set; }

    public string Status { get; set; } = string.Empty;

    public string ShippingFullName { get; set; } = string.Empty;

    public string ShippingAddress { get; set; } = string.Empty;

    public string ShippingCity { get; set; } = string.Empty;

    public string ShippingPostalCode { get; set; } = string.Empty;

    public string ShippingPhone { get; set; } = string.Empty;

    public string? Notes { get; set; }

    public List<OrderItemResponseDto> Items { get; set; } = new();

    public PaymentResponseDto? Payment { get; set; }
}
