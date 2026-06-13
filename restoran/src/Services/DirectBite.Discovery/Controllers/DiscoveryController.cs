using DirectBite.Discovery.Models;
using DirectBite.Discovery.Services;
using DirectBite.Shared.Contracts.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace DirectBite.Discovery.Controllers;

/// <summary>
/// REST API controller for P2P node discovery and registration.
/// Acts as the "entry beacon" for the restaurant node in the network.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class DiscoveryController : ControllerBase
{
    private readonly INodeRegistryService _registryService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<DiscoveryController> _logger;

    public DiscoveryController(
        INodeRegistryService registryService,
        IConfiguration configuration,
        ILogger<DiscoveryController> logger)
    {
        _registryService = registryService;
        _configuration = configuration;
        _logger = logger;
    }

    /// <summary>
    /// Register this restaurant node in the P2P network.
    /// </summary>
    [HttpPost("register")]
    public async Task<ActionResult<object>> RegisterNode([FromBody] RegisterNodeRequest request)
    {
        try
        {
            var nodeId = await _registryService.RegisterNodeAsync(request);
            
            // Store the nodeId in configuration for the heartbeat service
            _configuration["Node:Id"] = nodeId;

            return Ok(new
            {
                success = true,
                nodeId,
                message = $"Node '{request.Name}' successfully registered in the P2P network.",
                ttlSeconds = 30,
                heartbeatIntervalSeconds = 10
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to register node");
            return StatusCode(500, new { success = false, message = "Failed to register node." });
        }
    }

    /// <summary>
    /// Unregister a node from the P2P network.
    /// </summary>
    [HttpDelete("unregister/{nodeId}")]
    public async Task<ActionResult<object>> UnregisterNode(string nodeId)
    {
        try
        {
            await _registryService.UnregisterNodeAsync(nodeId);
            return Ok(new { success = true, message = $"Node '{nodeId}' unregistered from the network." });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to unregister node: {NodeId}", nodeId);
            return StatusCode(500, new { success = false, message = "Failed to unregister node." });
        }
    }

    /// <summary>
    /// Get all active restaurant nodes in the network.
    /// </summary>
    [HttpGet("nodes")]
    public async Task<ActionResult<IEnumerable<NodeInfoDto>>> GetAllNodes()
    {
        var nodes = await _registryService.GetAllNodesAsync();
        return Ok(nodes);
    }

    /// <summary>
    /// Discover nearby restaurant nodes based on geographic proximity.
    /// Uses Haversine formula for distance calculation.
    /// </summary>
    [HttpPost("discover")]
    public async Task<ActionResult<IEnumerable<NodeInfoDto>>> DiscoverNearbyNodes(
        [FromBody] DiscoverNodesRequest request)
    {
        var nodes = await _registryService.DiscoverNearbyNodesAsync(
            request.Latitude, request.Longitude, request.RadiusKm);
        
        return Ok(nodes);
    }

    /// <summary>
    /// Get a specific node's information.
    /// </summary>
    [HttpGet("nodes/{nodeId}")]
    public async Task<ActionResult<NodeInfoDto>> GetNode(string nodeId)
    {
        var node = await _registryService.GetNodeAsync(nodeId);
        
        if (node == null)
            return NotFound(new { message = $"Node '{nodeId}' not found or offline." });
        
        return Ok(node);
    }

    /// <summary>
    /// Health check endpoint for the discovery service.
    /// </summary>
    [HttpGet("health")]
    public async Task<ActionResult<object>> HealthCheck()
    {
        var nodeId = _configuration["Node:Id"];
        var isAlive = !string.IsNullOrEmpty(nodeId) && await _registryService.IsNodeAliveAsync(nodeId);
        
        return Ok(new
        {
            service = "DirectBite.Discovery",
            status = "Healthy",
            nodeId = nodeId ?? "Not registered",
            nodeAlive = isAlive,
            timestamp = DateTime.UtcNow
        });
    }

    /// <summary>
    /// Manually trigger a heartbeat refresh for the current node.
    /// </summary>
    [HttpPost("heartbeat/{nodeId}")]
    public async Task<ActionResult<object>> SendHeartbeat(string nodeId)
    {
        var isAlive = await _registryService.IsNodeAliveAsync(nodeId);
        if (!isAlive)
            return NotFound(new { message = $"Node '{nodeId}' not found." });

        await _registryService.RefreshHeartbeatAsync(nodeId);
        return Ok(new { success = true, message = "Heartbeat refreshed.", nodeId });
    }
}
