using ECommerce.Api.DTOs.Orders;
using ECommerce.Api.Models;
using ECommerce.Api.Repositories.Interfaces;
using ECommerce.Api.Services.Interfaces;

namespace ECommerce.Api.Services;

public class OrderService : IOrderService
{
    private readonly IOrderRepository _orderRepository;
    private readonly ICartRepository _cartRepository;

    public OrderService(
        IOrderRepository orderRepository,
        ICartRepository cartRepository)
    {
        _orderRepository = orderRepository;
        _cartRepository = cartRepository;
    }

    public async Task<OrderResponseDto> CheckoutAsync(int userId, CheckoutRequestDto dto)
    {
        if (userId <= 0)
        {
            throw new ArgumentException("Invalid user ID.");
        }

        ArgumentNullException.ThrowIfNull(dto);

        if (!Enum.IsDefined(typeof(PaymentMethod), dto.PaymentMethod))
        {
            throw new ArgumentException("Invalid payment method.");
        }

        ValidatePaymentDetails(dto);

        var cart = await _cartRepository.GetByUserIdAsync(userId);
        if (cart == null || cart.CartItems.Count == 0)
        {
            throw new InvalidOperationException("Your shopping cart is empty.");
        }

        await using var transaction = await _orderRepository.BeginTransactionAsync();

        try
        {
            var orderItems = new List<OrderItem>();
            decimal totalAmount = 0m;

            foreach (var cartItem in cart.CartItems)
            {
                var product = cartItem.Product;

                if (product == null || !product.IsActive ||
                    (product.Category != null && !product.Category.IsActive))
                {
                    throw new InvalidOperationException(
                        $"Product '{product?.ProductName ?? cartItem.ProductId.ToString()}' is no longer available.");
                }

                if (cartItem.Quantity <= 0)
                {
                    throw new InvalidOperationException(
                        $"Invalid quantity for product '{product.ProductName}'.");
                }

                var availableStock = product.Inventory?.StockQuantity ?? 0;
                if (availableStock < cartItem.Quantity || product.Inventory == null)
                {
                    throw new InvalidOperationException(
                        $"Insufficient stock for '{product.ProductName}'. Available: {availableStock}.");
                }

                // Server-authoritative unit price and total calculation
                var unitPrice = product.Price;
                totalAmount += unitPrice * cartItem.Quantity;

                product.Inventory.StockQuantity -= cartItem.Quantity;
                product.Inventory.LastUpdated = DateTime.UtcNow;

                orderItems.Add(new OrderItem
                {
                    ProductId = product.ProductId,
                    Quantity = cartItem.Quantity,
                    UnitPrice = unitPrice,
                    Product = product
                });
            }

            var notes = dto.DeliveryInstructions?
                .Where(instruction => !string.IsNullOrWhiteSpace(instruction))
                .Select(instruction => instruction.Trim())
                .ToList();

            var order = new Order
            {
                UserId = userId,
                OrderDate = DateTime.UtcNow,
                TotalAmount = totalAmount,
                Status = OrderStatus.Pending,
                ShippingFullName = dto.ShippingFullName.Trim(),
                ShippingAddress = dto.ShippingAddress.Trim(),
                ShippingCity = dto.ShippingCity.Trim(),
                ShippingPostalCode = dto.ShippingPostalCode.Trim(),
                ShippingPhone = dto.ShippingPhone.Trim(),
                Notes = notes is { Count: > 0 } ? string.Join(" | ", notes) : null,
                OrderItems = orderItems
            };

            var createdOrder = await _orderRepository.CreateOrderAsync(order);

            // Simulate payment processing within the same database transaction
            if (dto.SimulatePaymentFailure)
            {
                throw new InvalidOperationException(
                    "Payment authorization failed. Order has been rolled back.");
            }

            var payment = CreateSimulatedPayment(createdOrder, dto);
            await _orderRepository.AddPaymentAsync(payment);
            createdOrder.Payment = payment;

            createdOrder.Status = OrderStatus.Confirmed;
            await _orderRepository.UpdateOrderAsync(createdOrder);

            await _cartRepository.ClearCartAsync(cart);

            await transaction.CommitAsync();

            var reloaded = await _orderRepository.GetByIdAsync(createdOrder.OrderId);
            return MapToResponse(reloaded ?? createdOrder);
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<List<OrderResponseDto>> GetMyOrdersAsync(int userId)
    {
        if (userId <= 0)
        {
            throw new ArgumentException("Invalid user ID.");
        }

        var orders = await _orderRepository.GetByUserIdAsync(userId);
        return orders.Select(MapToResponse).ToList();
    }

    public async Task<OrderResponseDto> GetOrderByIdAsync(
        int userId,
        int orderId,
        bool isAdmin = false)
    {
        if (orderId <= 0)
        {
            throw new ArgumentException("Invalid order ID.");
        }

        var order = await _orderRepository.GetByIdAsync(orderId);
        if (order == null)
        {
            throw new KeyNotFoundException("Order not found.");
        }

        if (!isAdmin && order.UserId != userId)
        {
            throw new UnauthorizedAccessException("You are not authorized to access this order.");
        }

        return MapToResponse(order);
    }

    public async Task<OrderResponseDto> CancelOrderAsync(
        int userId,
        int orderId,
        bool isAdmin = false)
    {
        if (orderId <= 0)
        {
            throw new ArgumentException("Invalid order ID.");
        }

        var order = await _orderRepository.GetByIdAsync(orderId);
        if (order == null)
        {
            throw new KeyNotFoundException("Order not found.");
        }

        if (!isAdmin && order.UserId != userId)
        {
            throw new UnauthorizedAccessException("You are not authorized to cancel this order.");
        }

        if (order.Status == OrderStatus.Cancelled)
        {
            throw new InvalidOperationException("Order is already cancelled.");
        }

        if (order.Status == OrderStatus.Shipped || order.Status == OrderStatus.Delivered)
        {
            throw new InvalidOperationException("Shipped or delivered orders cannot be cancelled.");
        }

        await using var transaction = await _orderRepository.BeginTransactionAsync();

        try
        {
            RestoreInventory(order);
            order.Status = OrderStatus.Cancelled;

            if (order.Payment != null)
            {
                order.Payment.PaymentStatus =
                    order.Payment.PaymentStatus == PaymentStatus.Successful
                        ? PaymentStatus.Refunded
                        : PaymentStatus.Failed;
            }

            await _orderRepository.UpdateOrderAsync(order);
            await transaction.CommitAsync();

            return MapToResponse(order);
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<List<OrderResponseDto>> GetAllOrdersAsync()
    {
        var orders = await _orderRepository.GetAllAsync();
        return orders.Select(MapToResponse).ToList();
    }

    public async Task<OrderResponseDto> UpdateOrderStatusAsync(
        int orderId,
        UpdateOrderStatusDto dto)
    {
        if (orderId <= 0)
        {
            throw new ArgumentException("Invalid order ID.");
        }

        ArgumentNullException.ThrowIfNull(dto);

        if (!Enum.IsDefined(typeof(OrderStatus), dto.Status))
        {
            throw new ArgumentException("Invalid order status.");
        }

        var order = await _orderRepository.GetByIdAsync(orderId);
        if (order == null)
        {
            throw new KeyNotFoundException("Order not found.");
        }

        if (order.Status == dto.Status)
        {
            return MapToResponse(order);
        }

        if (order.Status == OrderStatus.Cancelled)
        {
            throw new InvalidOperationException("Cancelled orders cannot be updated.");
        }

        if (order.Status == OrderStatus.Delivered)
        {
            throw new InvalidOperationException("Delivered orders cannot be modified.");
        }

        if (dto.Status == OrderStatus.Cancelled)
        {
            return await CancelOrderAsync(order.UserId, orderId, isAdmin: true);
        }

        var isValidTransition = (order.Status, dto.Status) switch
        {
            (OrderStatus.Pending, OrderStatus.Confirmed) => true,
            (OrderStatus.Confirmed, OrderStatus.Shipped) => true,
            (OrderStatus.Shipped, OrderStatus.Delivered) => true,
            _ => false
        };

        if (!isValidTransition)
        {
            throw new InvalidOperationException(
                $"Cannot transition order from {order.Status} to {dto.Status}.");
        }

        order.Status = dto.Status;

        // If COD order is delivered, mark payment as successful
        if (dto.Status == OrderStatus.Delivered &&
            order.Payment != null &&
            order.Payment.PaymentMethod == PaymentMethod.CashOnDelivery &&
            order.Payment.PaymentStatus == PaymentStatus.Pending)
        {
            order.Payment.PaymentStatus = PaymentStatus.Successful;
            order.Payment.PaymentDate = DateTime.UtcNow;
        }

        await _orderRepository.UpdateOrderAsync(order);
        return MapToResponse(order);
    }

    private static void ValidatePaymentDetails(CheckoutRequestDto dto)
    {
        if (dto.PaymentMethod == PaymentMethod.Upi)
        {
            if (string.IsNullOrWhiteSpace(dto.UpiId) || !dto.UpiId.Contains('@'))
            {
                throw new InvalidOperationException(
                    "A valid UPI ID is required for UPI payments.");
            }
        }
        else if (dto.PaymentMethod == PaymentMethod.Card)
        {
            if (string.IsNullOrWhiteSpace(dto.CardLastFour) ||
                dto.CardLastFour.Trim().Length != 4 ||
                !dto.CardLastFour.Trim().All(char.IsDigit))
            {
                throw new InvalidOperationException(
                    "Valid card last 4 digits are required for card payments.");
            }
        }
    }

    private static Payment CreateSimulatedPayment(Order order, CheckoutRequestDto dto)
    {
        var token = Guid.NewGuid().ToString("N")[..10].ToUpperInvariant();

        return dto.PaymentMethod switch
        {
            PaymentMethod.CashOnDelivery => new Payment
            {
                OrderId = order.OrderId,
                Amount = order.TotalAmount,
                PaymentMethod = PaymentMethod.CashOnDelivery,
                PaymentStatus = PaymentStatus.Pending,
                TransactionReference = $"COD-{order.OrderId}-{token}",
                PaymentDate = null
            },
            PaymentMethod.Upi => new Payment
            {
                OrderId = order.OrderId,
                Amount = order.TotalAmount,
                PaymentMethod = PaymentMethod.Upi,
                PaymentStatus = PaymentStatus.Successful,
                TransactionReference = $"UPI-{order.OrderId}-{token}",
                PaymentDate = DateTime.UtcNow
            },
            PaymentMethod.Card => new Payment
            {
                OrderId = order.OrderId,
                Amount = order.TotalAmount,
                PaymentMethod = PaymentMethod.Card,
                PaymentStatus = PaymentStatus.Successful,
                TransactionReference = $"CARD-{dto.CardLastFour?.Trim()}-{token}",
                PaymentDate = DateTime.UtcNow
            },
            _ => throw new ArgumentException("Unsupported payment method.")
        };
    }

    private static void RestoreInventory(Order order)
    {
        foreach (var item in order.OrderItems)
        {
            if (item.Product?.Inventory != null)
            {
                item.Product.Inventory.StockQuantity += item.Quantity;
                item.Product.Inventory.LastUpdated = DateTime.UtcNow;
            }
        }
    }

    private static OrderResponseDto MapToResponse(Order order)
    {
        return new OrderResponseDto
        {
            OrderId = order.OrderId,
            UserId = order.UserId,
            CustomerName = order.User?.FullName ?? order.ShippingFullName,
            OrderDate = order.OrderDate,
            TotalAmount = order.TotalAmount,
            Status = order.Status.ToString(),
            ShippingFullName = order.ShippingFullName,
            ShippingAddress = order.ShippingAddress,
            ShippingCity = order.ShippingCity,
            ShippingPostalCode = order.ShippingPostalCode,
            ShippingPhone = order.ShippingPhone,
            Notes = order.Notes,
            Items = order.OrderItems.Select(oi => new OrderItemResponseDto
            {
                OrderItemId = oi.OrderItemId,
                ProductId = oi.ProductId,
                ProductName = oi.Product?.ProductName ?? string.Empty,
                ImageUrl = oi.Product?.ImageUrl,
                Quantity = oi.Quantity,
                UnitPrice = oi.UnitPrice,
                Subtotal = oi.UnitPrice * oi.Quantity
            }).ToList(),
            Payment = order.Payment == null
                ? null
                : new PaymentResponseDto
                {
                    PaymentId = order.Payment.PaymentId,
                    Amount = order.Payment.Amount,
                    PaymentMethod = order.Payment.PaymentMethod.ToString(),
                    PaymentStatus = order.Payment.PaymentStatus.ToString(),
                    TransactionReference = order.Payment.TransactionReference,
                    PaymentDate = order.Payment.PaymentDate
                }
        };
    }
}
