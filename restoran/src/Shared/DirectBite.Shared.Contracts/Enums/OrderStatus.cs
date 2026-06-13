namespace DirectBite.Shared.Contracts.Enums;

/// <summary>
/// Represents the lifecycle states of an order in the DirectBite system.
/// State transitions follow a strict state machine pattern.
/// </summary>
public enum OrderStatus
{
    /// <summary>Order has been placed by the customer, awaiting restaurant confirmation.</summary>
    Pending = 0,

    /// <summary>Restaurant has accepted the order and will begin preparation.</summary>
    Accepted = 1,

    /// <summary>Order is currently being prepared in the kitchen.</summary>
    Preparing = 2,

    /// <summary>Order has left the restaurant and is on its way to the customer.</summary>
    OutForDelivery = 3,

    /// <summary>Order has been successfully delivered to the customer.</summary>
    Delivered = 4,

    /// <summary>Order has been cancelled (by customer or restaurant).</summary>
    Cancelled = 5
}
