namespace DirectBite.Shared.Contracts.Events;

/// <summary>
/// Event published when a restaurant accepts a pending order.
/// </summary>
public record OrderAcceptedEvent
{
    public Guid OrderId { get; init; }
    public int EstimatedPreparationMinutes { get; init; }
    public DateTime AcceptedAt { get; init; }
}
