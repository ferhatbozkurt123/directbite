namespace DirectBite.Shared.Contracts.Events;

/// <summary>
/// Event published when a new order is placed by a customer.
/// Consumed by the Notification Service to push real-time alerts.
/// </summary>
public record OrderPlacedEvent
{
    public Guid OrderId { get; init; }
    public string CustomerName { get; init; } = string.Empty;
    public string CustomerPhone { get; init; } = string.Empty;
    public string CustomerAddress { get; init; } = string.Empty;
    public decimal TotalAmount { get; init; }
    public int ItemCount { get; init; }
    public DateTime PlacedAt { get; init; }
}
