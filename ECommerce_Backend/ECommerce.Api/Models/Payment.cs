namespace ECommerce.Api.Models;

public class Payment
{
    public int PaymentId { get; set; }

    public int OrderId { get; set; }

    public decimal Amount { get; set; }

    public PaymentMethod PaymentMethod { get; set; }

    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Pending;

    public string? TransactionReference { get; set; }

    public DateTime? PaymentDate { get; set; }

    public Order Order { get; set; } = null!;
}