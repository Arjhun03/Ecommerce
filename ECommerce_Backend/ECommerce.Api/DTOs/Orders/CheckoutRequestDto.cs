using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using ECommerce.Api.Models;

namespace ECommerce.Api.DTOs.Orders;

public class CheckoutRequestDto
{
    [Required(ErrorMessage = "Recipient full name is required.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Full name must be between 2 and 100 characters.")]
    public string ShippingFullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Shipping address is required.")]
    [StringLength(250, MinimumLength = 5, ErrorMessage = "Address must be between 5 and 250 characters.")]
    public string ShippingAddress { get; set; } = string.Empty;

    [Required(ErrorMessage = "City is required.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "City must be between 2 and 100 characters.")]
    public string ShippingCity { get; set; } = string.Empty;

    [Required(ErrorMessage = "Postal code is required.")]
    [RegularExpression(@"^\d{5,6}$", ErrorMessage = "Postal code must be 5 or 6 digits.")]
    public string ShippingPostalCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Phone number is required.")]
    [RegularExpression(@"^\+?[0-9]{10,15}$", ErrorMessage = "Enter a valid 10 to 15 digit phone number.")]
    public string ShippingPhone { get; set; } = string.Empty;

    [Required]
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public PaymentMethod PaymentMethod { get; set; }

    [StringLength(100)]
    public string? UpiId { get; set; }

    [RegularExpression(@"^\d{4}$", ErrorMessage = "Card last four digits must be 4 digits.")]
    public string? CardLastFour { get; set; }

    public bool SimulatePaymentFailure { get; set; }

    public List<string>? DeliveryInstructions { get; set; }
}
