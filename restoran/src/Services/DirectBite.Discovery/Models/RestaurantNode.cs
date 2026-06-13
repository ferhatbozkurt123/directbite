namespace DirectBite.Discovery.Models;

/// <summary>
/// Represents a restaurant node in the P2P network.
/// Stored in Redis with TTL-based automatic expiration.
/// </summary>
public class RestaurantNode
{
    public string NodeId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public string CuisineType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsOnline { get; set; } = true;
    public DateTime LastHeartbeat { get; set; } = DateTime.UtcNow;
    public DateTime RegisteredAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Request model for registering a new node in the network.
/// </summary>
public class RegisterNodeRequest
{
    public string Name { get; set; } = string.Empty;
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public string CuisineType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

/// <summary>
/// Request model for discovering nearby nodes.
/// </summary>
public class DiscoverNodesRequest
{
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public double RadiusKm { get; set; } = 10.0;
}
