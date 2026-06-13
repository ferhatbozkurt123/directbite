using DirectBite.Shared.Contracts.Enums;

namespace DirectBite.Order.Services;

/// <summary>
/// State machine that enforces valid order status transitions.
/// Prevents invalid state changes (e.g., Delivered → Pending).
/// </summary>
public static class OrderStateMachine
{
    private static readonly Dictionary<OrderStatus, OrderStatus[]> Transitions = new()
    {
        [OrderStatus.Pending] = [OrderStatus.Accepted, OrderStatus.Cancelled],
        [OrderStatus.Accepted] = [OrderStatus.Preparing, OrderStatus.Cancelled],
        [OrderStatus.Preparing] = [OrderStatus.OutForDelivery],
        [OrderStatus.OutForDelivery] = [OrderStatus.Delivered],
        [OrderStatus.Delivered] = [],
        [OrderStatus.Cancelled] = []
    };

    public static bool CanTransition(OrderStatus current, OrderStatus next)
        => Transitions.TryGetValue(current, out var valid) && valid.Contains(next);

    public static OrderStatus[] GetValidTransitions(OrderStatus current)
        => Transitions.TryGetValue(current, out var valid) ? valid : [];

    public static string GetStatusMessage(OrderStatus status) => status switch
    {
        OrderStatus.Pending => "Siparişiniz alındı, restoran onayı bekleniyor.",
        OrderStatus.Accepted => "Siparişiniz kabul edildi, hazırlanmaya başlanacak.",
        OrderStatus.Preparing => "Siparişiniz hazırlanıyor!",
        OrderStatus.OutForDelivery => "Siparişiniz yola çıktı!",
        OrderStatus.Delivered => "Siparişiniz teslim edildi. Afiyet olsun!",
        OrderStatus.Cancelled => "Siparişiniz iptal edildi.",
        _ => "Bilinmeyen durum."
    };
}
