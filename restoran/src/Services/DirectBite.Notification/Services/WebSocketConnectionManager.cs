using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace DirectBite.Notification.Services;

/// <summary>
/// Thread-safe WebSocket connection manager.
/// Tracks connections by orderId so notifications are pushed to the right clients.
/// </summary>
public class WebSocketConnectionManager
{
    // orderId -> list of WebSocket connections tracking that order
    private readonly ConcurrentDictionary<string, ConcurrentBag<WebSocket>> _connections = new();

    public void AddConnection(string orderId, WebSocket socket)
    {
        _connections.AddOrUpdate(
            orderId,
            _ => new ConcurrentBag<WebSocket> { socket },
            (_, bag) => { bag.Add(socket); return bag; });
    }

    public void RemoveConnection(string orderId, WebSocket socket)
    {
        if (_connections.TryGetValue(orderId, out var bag))
        {
            var remaining = new ConcurrentBag<WebSocket>(
                bag.Where(s => s != socket && s.State == WebSocketState.Open));
            
            if (remaining.IsEmpty)
                _connections.TryRemove(orderId, out _);
            else
                _connections[orderId] = remaining;
        }
    }

    public async Task SendToOrderAsync(string orderId, object message)
    {
        if (!_connections.TryGetValue(orderId, out var bag)) return;

        var json = JsonSerializer.Serialize(message);
        var bytes = Encoding.UTF8.GetBytes(json);
        var segment = new ArraySegment<byte>(bytes);

        foreach (var socket in bag)
        {
            if (socket.State == WebSocketState.Open)
            {
                try
                {
                    await socket.SendAsync(segment, WebSocketMessageType.Text, true, CancellationToken.None);
                }
                catch { /* Socket may have closed */ }
            }
        }
    }

    public async Task BroadcastAsync(object message)
    {
        var json = JsonSerializer.Serialize(message);
        var bytes = Encoding.UTF8.GetBytes(json);
        var segment = new ArraySegment<byte>(bytes);

        foreach (var bag in _connections.Values)
        {
            foreach (var socket in bag)
            {
                if (socket.State == WebSocketState.Open)
                {
                    try
                    {
                        await socket.SendAsync(segment, WebSocketMessageType.Text, true, CancellationToken.None);
                    }
                    catch { /* Ignore dead sockets */ }
                }
            }
        }
    }

    public int GetActiveConnectionCount()
        => _connections.Values.Sum(bag => bag.Count(s => s.State == WebSocketState.Open));
}
