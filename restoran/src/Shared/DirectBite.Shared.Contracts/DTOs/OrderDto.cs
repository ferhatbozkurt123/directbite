using DirectBite.Shared.Contracts.Enums;

namespace DirectBite.Shared.Contracts.DTOs;

/// <summary>
/// Data transfer object representing a complete order with its items.
/// </summary>
public record OrderDto
{
    public Guid Id { get; init; }
    public string CustomerName { get; init; } = string.Empty;
    public string CustomerPhone { get; init; } = string.Empty;
    public string CustomerAddress { get; init; } = string.Empty;
    public decimal TotalAmount { get; init; }
    public OrderStatus Status { get; init; }
    public PaymentMethod PaymentMethod { get; init; }
    public string? Notes { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; init; }
    public List<OrderItemDto> Items { get; init; } = new();
}

/// <summary>
/// Data transfer object for an individual item within an order.
/// </summary>
public record OrderItemDto
{
    public Guid Id { get; init; }
    public Guid ProductId { get; init; }
    public string ProductName { get; init; } = string.Empty;
    public decimal UnitPrice { get; init; }
    public int Quantity { get; init; }
    public decimal Subtotal { get; init; }
}

/// <summary>
/// Request model for placing a new order.
/// </summary>
public record PlaceOrderRequest
{
    public string CustomerName { get; init; } = string.Empty;
    public string CustomerPhone { get; init; } = string.Empty;
    public string CustomerAddress { get; init; } = string.Empty;
    public PaymentMethod PaymentMethod { get; init; }
    public string? Notes { get; init; }
    public List<OrderItemRequest> Items { get; init; } = new();
}

/// <summary>
/// Request model for an individual item in an order placement.
/// </summary>
public record OrderItemRequest
{
    public Guid ProductId { get; init; }
    public int Quantity { get; init; }
}

/// <summary>
/// Request model for updating order status.
/// </summary>
public record UpdateOrderStatusRequest
{
    public OrderStatus NewStatus { get; init; }
}
