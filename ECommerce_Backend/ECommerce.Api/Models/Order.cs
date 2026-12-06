namespace ECommerce.Api.Models;

public class Order
{
    public int OrderId { get; set; }

    public int UserId { get; set; }

    public DateTime OrderDate { get; set; } = DateTime.UtcNow;

    public decimal TotalAmount { get; set; }

    public OrderStatus Status { get; set; } = OrderStatus.Pending;

    public User User { get; set; } = null!;

    public Payment? Payment { get; set; }

    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
}