using System.Net.WebSockets;
using DirectBite.Notification.Services;

namespace DirectBite.Notification.Middleware;

/// <summary>
/// WebSocket middleware that handles connection upgrade requests.
/// Clients connect to /ws/track/{orderId} to receive live order updates.
/// </summary>
public class WebSocketMiddleware
{
    private readonly RequestDelegate _next;
    private readonly WebSocketConnectionManager _connectionManager;
    private readonly ILogger<WebSocketMiddleware> _logger;

    public WebSocketMiddleware(
        RequestDelegate next,
        WebSocketConnectionManager connectionManager,
        ILogger<WebSocketMiddleware> logger)
    {
        _next = next;
        _connectionManager = connectionManager;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (context.Request.Path.StartsWithSegments("/ws/track") && context.WebSockets.IsWebSocketRequest)
        {
            var orderId = context.Request.Path.Value?.Split('/').LastOrDefault() ?? "unknown";
            var webSocket = await context.WebSockets.AcceptWebSocketAsync();
            
            _connectionManager.AddConnection(orderId, webSocket);
            _logger.LogInformation("WebSocket connected for order: {OrderId}. Active: {Count}",
                orderId, _connectionManager.GetActiveConnectionCount());

            // Send welcome message
            await _connectionManager.SendToOrderAsync(orderId, new
            {
                type = "CONNECTED",
                payload = new
                {
                    orderId,
                    message = "Connected! You will receive live order status updates.",
                    timestamp = DateTime.UtcNow
                }
            });

            // Keep connection alive
            await KeepAliveAsync(webSocket, orderId);
            
            _connectionManager.RemoveConnection(orderId, webSocket);
            _logger.LogInformation("WebSocket disconnected for order: {OrderId}", orderId);
        }
        else
        {
            await _next(context);
        }
    }

    private async Task KeepAliveAsync(WebSocket webSocket, string orderId)
    {
        var buffer = new byte[1024 * 4];
        
        try
        {
            while (webSocket.State == WebSocketState.Open)
            {
                var result = await webSocket.ReceiveAsync(
                    new ArraySegment<byte>(buffer), CancellationToken.None);

                if (result.MessageType == WebSocketMessageType.Close)
                {
                    await webSocket.CloseAsync(
                        WebSocketCloseStatus.NormalClosure, "Closing", CancellationToken.None);
                    break;
                }
            }
        }
        catch (WebSocketException ex)
        {
            _logger.LogWarning("WebSocket error for order {OrderId}: {Message}", orderId, ex.Message);
        }
    }
}
