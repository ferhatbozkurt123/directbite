using DirectBite.Shared.Contracts.Enums;

namespace DirectBite.Shared.Contracts.Events;

/// <summary>
/// Event published when an order's status transitions to a new state.
/// Consumed by the Notification Service to push live status updates via WebSocket.
/// </summary>
public record OrderStatusChangedEvent
{
    public Guid OrderId { get; init; }
    public OrderStatus PreviousStatus { get; init; }
    public OrderStatus NewStatus { get; init; }
    public string Message { get; init; } = string.Empty;
    public DateTime ChangedAt { get; init; }
}
