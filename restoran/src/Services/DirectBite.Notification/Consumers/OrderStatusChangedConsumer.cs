using DirectBite.Notification.Services;
using DirectBite.Shared.Contracts.Events;
using MassTransit;

namespace DirectBite.Notification.Consumers;

/// <summary>
/// Consumes OrderStatusChangedEvent from RabbitMQ and pushes
/// live status updates to connected WebSocket clients.
/// </summary>
public class OrderStatusChangedConsumer : IConsumer<OrderStatusChangedEvent>
{
    private readonly WebSocketConnectionManager _connectionManager;
    private readonly ILogger<OrderStatusChangedConsumer> _logger;

    public OrderStatusChangedConsumer(
        WebSocketConnectionManager connectionManager,
        ILogger<OrderStatusChangedConsumer> logger)
    {
        _connectionManager = connectionManager;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<OrderStatusChangedEvent> context)
    {
        var evt = context.Message;
        _logger.LogInformation("OrderStatusChanged: {OrderId} {Prev} → {New}",
            evt.OrderId, evt.PreviousStatus, evt.NewStatus);

        await _connectionManager.SendToOrderAsync(evt.OrderId.ToString(), new
        {
            type = "ORDER_STATUS_UPDATE",
            payload = new
            {
                orderId = evt.OrderId,
                previousStatus = evt.PreviousStatus.ToString(),
                status = evt.NewStatus.ToString(),
                message = evt.Message,
                timestamp = evt.ChangedAt
            }
        });
    }
}
