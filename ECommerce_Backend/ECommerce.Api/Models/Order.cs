namespace ECommerce.Api.Models;

public class Order
{
    public int OrderId { get; set; }

    public int UserId { get; set; }

    public DateTime OrderDate { get; set; } = DateTime.UtcNow;

    public decimal TotalAmount { get; set; }

    public OrderStatus Status { get; set; } = OrderStatus.Pending;

    public string ShippingFullName { get; set; } = string.Empty;

    public string ShippingAddress { get; set; } = string.Empty;

    public string ShippingCity { get; set; } = string.Empty;

    public string ShippingPostalCode { get; set; } = string.Empty;

    public string ShippingPhone { get; set; } = string.Empty;

    public string? Notes { get; set; }

    public User User { get; set; } = null!;

    public Payment? Payment { get; set; }

    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
}