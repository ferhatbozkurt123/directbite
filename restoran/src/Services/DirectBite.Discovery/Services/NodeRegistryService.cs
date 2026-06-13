using DirectBite.Discovery.Models;
using DirectBite.Shared.Contracts.DTOs;
using StackExchange.Redis;
using System.Text.Json;

namespace DirectBite.Discovery.Services;

/// <summary>
/// Redis-backed service for managing restaurant node registration,
/// heartbeats, and P2P network discovery.
/// 
/// Key Design:
///   node:{nodeId} → Redis Hash with 30s TTL
///   Heartbeat refreshes TTL every 10 seconds
///   Expired nodes are automatically removed by Redis
/// </summary>
public interface INodeRegistryService
{
    Task<string> RegisterNodeAsync(RegisterNodeRequest request);
    Task UnregisterNodeAsync(string nodeId);
    Task<IEnumerable<NodeInfoDto>> GetAllNodesAsync();
    Task<IEnumerable<NodeInfoDto>> DiscoverNearbyNodesAsync(double latitude, double longitude, double radiusKm);
    Task<NodeInfoDto?> GetNodeAsync(string nodeId);
    Task RefreshHeartbeatAsync(string nodeId);
    Task<bool> IsNodeAliveAsync(string nodeId);
}

public class NodeRegistryService : INodeRegistryService
{
    private readonly IConnectionMultiplexer _redis;
    private readonly ILogger<NodeRegistryService> _logger;
    private const string NodeKeyPrefix = "node:";
    private static readonly TimeSpan NodeTtl = TimeSpan.FromSeconds(30);

    public NodeRegistryService(IConnectionMultiplexer redis, ILogger<NodeRegistryService> logger)
    {
        _redis = redis;
        _logger = logger;
    }

    public async Task<string> RegisterNodeAsync(RegisterNodeRequest request)
    {
        var db = _redis.GetDatabase();
        var nodeId = Guid.NewGuid().ToString("N")[..12]; // Short unique ID
        var key = $"{NodeKeyPrefix}{nodeId}";

        var hashEntries = new HashEntry[]
        {
            new("name", request.Name),
            new("host", request.Host),
            new("port", request.Port.ToString()),
            new("latitude", request.Latitude.ToString("F6")),
            new("longitude", request.Longitude.ToString("F6")),
            new("cuisineType", request.CuisineType),
            new("description", request.Description),
            new("isOnline", "true"),
            new("lastHeartbeat", DateTime.UtcNow.ToString("O")),
            new("registeredAt", DateTime.UtcNow.ToString("O"))
        };

        await db.HashSetAsync(key, hashEntries);
        await db.KeyExpireAsync(key, NodeTtl);

        _logger.LogInformation("Node registered: {NodeId} ({Name}) at {Host}:{Port}",
            nodeId, request.Name, request.Host, request.Port);

        return nodeId;
    }

    public async Task UnregisterNodeAsync(string nodeId)
    {
        var db = _redis.GetDatabase();
        var key = $"{NodeKeyPrefix}{nodeId}";
        await db.KeyDeleteAsync(key);

        _logger.LogInformation("Node unregistered: {NodeId}", nodeId);
    }

    public async Task<IEnumerable<NodeInfoDto>> GetAllNodesAsync()
    {
        var server = _redis.GetServer(_redis.GetEndPoints().First());
        var keys = server.Keys(pattern: $"{NodeKeyPrefix}*");
        var nodes = new List<NodeInfoDto>();

        foreach (var key in keys)
        {
            var node = await GetNodeFromRedisAsync(key.ToString());
            if (node != null)
                nodes.Add(node);
        }

        return nodes;
    }

    public async Task<IEnumerable<NodeInfoDto>> DiscoverNearbyNodesAsync(
        double latitude, double longitude, double radiusKm)
    {
        var allNodes = await GetAllNodesAsync();
        
        return allNodes
            .Select(n => n with
            {
                DistanceKm = CalculateDistanceKm(latitude, longitude, n.Latitude, n.Longitude)
            })
            .Where(n => n.DistanceKm <= radiusKm)
            .OrderBy(n => n.DistanceKm)
            .ToList();
    }

    public async Task<NodeInfoDto?> GetNodeAsync(string nodeId)
    {
        var key = $"{NodeKeyPrefix}{nodeId}";
        return await GetNodeFromRedisAsync(key);
    }

    public async Task RefreshHeartbeatAsync(string nodeId)
    {
        var db = _redis.GetDatabase();
        var key = $"{NodeKeyPrefix}{nodeId}";

        if (await db.KeyExistsAsync(key))
        {
            await db.HashSetAsync(key, "lastHeartbeat", DateTime.UtcNow.ToString("O"));
            await db.KeyExpireAsync(key, NodeTtl);
            _logger.LogDebug("Heartbeat refreshed for node: {NodeId}", nodeId);
        }
    }

    public async Task<bool> IsNodeAliveAsync(string nodeId)
    {
        var db = _redis.GetDatabase();
        var key = $"{NodeKeyPrefix}{nodeId}";
        return await db.KeyExistsAsync(key);
    }

    private async Task<NodeInfoDto?> GetNodeFromRedisAsync(string key)
    {
        var db = _redis.GetDatabase();
        var hash = await db.HashGetAllAsync(key);

        if (hash.Length == 0)
            return null;

        var dict = hash.ToDictionary(h => h.Name.ToString(), h => h.Value.ToString());
        var nodeId = key.Replace(NodeKeyPrefix, "");

        return new NodeInfoDto
        {
            NodeId = nodeId,
            Name = dict.GetValueOrDefault("name", ""),
            Host = dict.GetValueOrDefault("host", ""),
            Port = int.TryParse(dict.GetValueOrDefault("port", "0"), out var port) ? port : 0,
            Latitude = double.TryParse(dict.GetValueOrDefault("latitude", "0"), out var lat) ? lat : 0,
            Longitude = double.TryParse(dict.GetValueOrDefault("longitude", "0"), out var lon) ? lon : 0,
            CuisineType = dict.GetValueOrDefault("cuisineType", ""),
            Description = dict.GetValueOrDefault("description", ""),
            IsOnline = dict.GetValueOrDefault("isOnline", "false") == "true",
            LastHeartbeat = DateTime.TryParse(dict.GetValueOrDefault("lastHeartbeat", ""),
                out var hb) ? hb : DateTime.MinValue
        };
    }

    /// <summary>
    /// Calculates the distance between two geographic coordinates using the Haversine formula.
    /// </summary>
    private static double CalculateDistanceKm(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6371; // Earth's radius in kilometers
        var dLat = ToRadians(lat2 - lat1);
        var dLon = ToRadians(lon2 - lon1);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(ToRadians(lat1)) * Math.Cos(ToRadians(lat2)) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return R * c;
    }

    private static double ToRadians(double degrees) => degrees * Math.PI / 180;
}
