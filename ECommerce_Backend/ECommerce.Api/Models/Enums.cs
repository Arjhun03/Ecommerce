namespace ECommerce.Api.Models;

public enum UserRole
{
    Customer = 1,
    Admin = 2
}

public enum OrderStatus
{
    Pending = 1,
    Confirmed = 2,
    Shipped = 3,
    Delivered = 4,
    Cancelled = 5
}

public enum PaymentMethod
{
    CashOnDelivery = 1,
    Upi = 2,
    Card = 3
}

public enum PaymentStatus
{
    Pending = 1,
    Successful = 2,
    Failed = 3,
    Refunded = 4
}