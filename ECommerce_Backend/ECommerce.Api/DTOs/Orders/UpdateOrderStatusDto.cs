using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using ECommerce.Api.Models;

namespace ECommerce.Api.DTOs.Orders;

public class UpdateOrderStatusDto
{
    [Required]
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public OrderStatus Status { get; set; }
}
