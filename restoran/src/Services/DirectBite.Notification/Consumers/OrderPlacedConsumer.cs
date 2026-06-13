using DirectBite.Notification.Services;
using DirectBite.Shared.Contracts.Events;
using MassTransit;

namespace DirectBite.Notification.Consumers;

/// <summary>
/// Consumes OrderPlacedEvent from RabbitMQ and pushes a WebSocket notification.
/// </summary>
public class OrderPlacedConsumer : IConsumer<OrderPlacedEvent>
{
    private readonly WebSocketConnectionManager _connectionManager;
    private readonly ILogger<OrderPlacedConsumer> _logger;

    public OrderPlacedConsumer(
        WebSocketConnectionManager connectionManager,
        ILogger<OrderPlacedConsumer> logger)
    {
        _connectionManager = connectionManager;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<OrderPlacedEvent> context)
    {
        var evt = context.Message;
        _logger.LogInformation("OrderPlaced event received: {OrderId}", evt.OrderId);

        await _connectionManager.SendToOrderAsync(evt.OrderId.ToString(), new
        {
            type = "ORDER_PLACED",
            payload = new
            {
                orderId = evt.OrderId,
                customerName = evt.CustomerName,
                totalAmount = evt.TotalAmount,
                itemCount = evt.ItemCount,
                message = "Siparişiniz başarıyla alındı!",
                timestamp = evt.PlacedAt
            }
        });

        // Also broadcast to restaurant dashboard listeners
        await _connectionManager.BroadcastAsync(new
        {
            type = "NEW_ORDER_ALERT",
            payload = new
            {
                orderId = evt.OrderId,
                customerName = evt.CustomerName,
                totalAmount = evt.TotalAmount,
                itemCount = evt.ItemCount
            }
        });
    }
}
