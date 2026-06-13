using DirectBite.Discovery.Models;
using DirectBite.Shared.Contracts.DTOs;

namespace DirectBite.Discovery.Services;

public class InMemoryNodeRegistryService : INodeRegistryService
{
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, NodeInfoDto> _nodes = new();
    private readonly ILogger<InMemoryNodeRegistryService> _logger;

    public InMemoryNodeRegistryService(ILogger<InMemoryNodeRegistryService> logger)
    {
        _logger = logger;
    }

    public Task<string> RegisterNodeAsync(RegisterNodeRequest request)
    {
        var nodeId = Guid.NewGuid().ToString("N")[..12];
        var node = new NodeInfoDto
        {
            NodeId = nodeId,
            Name = request.Name,
            Host = request.Host,
            Port = request.Port,
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            CuisineType = request.CuisineType,
            Description = request.Description,
            IsOnline = true,
            LastHeartbeat = DateTime.UtcNow
        };
        _nodes[nodeId] = node;
        _logger.LogInformation("In-Memory Node registered: {NodeId} ({Name}) at {Host}:{Port}", 
            nodeId, request.Name, request.Host, request.Port);
        return Task.FromResult(nodeId);
    }

    public Task UnregisterNodeAsync(string nodeId)
    {
        _nodes.TryRemove(nodeId, out _);
        _logger.LogInformation("In-Memory Node unregistered: {NodeId}", nodeId);
        return Task.CompletedTask;
    }

    public Task<IEnumerable<NodeInfoDto>> GetAllNodesAsync()
    {
        // Auto-remove expired heartbeats (TTL: 24h)
        var expiredKeys = _nodes.Where(n => DateTime.UtcNow - n.Value.LastHeartbeat > TimeSpan.FromHours(24))
                               .Select(n => n.Key)
                               .ToList();
        foreach (var key in expiredKeys)
        {
            _nodes.TryRemove(key, out _);
        }
        return Task.FromResult<IEnumerable<NodeInfoDto>>(_nodes.Values.ToList());
    }

    public async Task<IEnumerable<NodeInfoDto>> DiscoverNearbyNodesAsync(double latitude, double longitude, double radiusKm)
    {
        var all = await GetAllNodesAsync();
        return all.Select(n => n with {
            DistanceKm = CalculateDistanceKm(latitude, longitude, n.Latitude, n.Longitude)
        })
        .Where(n => n.DistanceKm <= radiusKm)
        .OrderBy(n => n.DistanceKm)
        .ToList();
    }

    public Task<NodeInfoDto?> GetNodeAsync(string nodeId)
    {
        if (_nodes.TryGetValue(nodeId, out var node))
        {
            if (DateTime.UtcNow - node.LastHeartbeat <= TimeSpan.FromHours(24))
                return Task.FromResult<NodeInfoDto?>(node);
            _nodes.TryRemove(nodeId, out _);
        }
        return Task.FromResult<NodeInfoDto?>(null);
    }

    public Task RefreshHeartbeatAsync(string nodeId)
    {
        if (_nodes.TryGetValue(nodeId, out var node))
        {
            _nodes[nodeId] = node with { LastHeartbeat = DateTime.UtcNow };
            _logger.LogDebug("In-Memory Heartbeat refreshed for: {NodeId}", nodeId);
        }
        return Task.CompletedTask;
    }

    public async Task<bool> IsNodeAliveAsync(string nodeId)
    {
        return (await GetNodeAsync(nodeId)) != null;
    }

    private static double CalculateDistanceKm(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6371;
        var dLat = (lat2 - lat1) * Math.PI / 180;
        var dLon = (lon2 - lon1) * Math.PI / 180;
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(lat1 * Math.PI / 180) * Math.Cos(lat2 * Math.PI / 180) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return R * c;
    }
}
