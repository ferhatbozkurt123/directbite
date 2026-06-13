namespace DirectBite.Shared.Contracts.DTOs;

/// <summary>
/// Data transfer object representing a restaurant node's metadata in the P2P network.
/// </summary>
public record NodeInfoDto
{
    public string NodeId { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Host { get; init; } = string.Empty;
    public int Port { get; init; }
    public double Latitude { get; init; }
    public double Longitude { get; init; }
    public string CuisineType { get; init; } = string.Empty;
    public bool IsOnline { get; init; }
    public DateTime LastHeartbeat { get; init; }
    public string Description { get; init; } = string.Empty;
    public double? DistanceKm { get; init; }
}
