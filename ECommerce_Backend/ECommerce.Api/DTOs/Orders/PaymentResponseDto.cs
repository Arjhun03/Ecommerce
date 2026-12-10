namespace ECommerce.Api.DTOs.Orders;

public class PaymentResponseDto
{
    public int PaymentId { get; set; }

    public decimal Amount { get; set; }

    public string PaymentMethod { get; set; } = string.Empty;

    public string PaymentStatus { get; set; } = string.Empty;

    public string? TransactionReference { get; set; }

    public DateTime? PaymentDate { get; set; }
}
