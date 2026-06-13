using DirectBite.Discovery.Services;

namespace DirectBite.Discovery.BackgroundServices;

/// <summary>
/// Background service that periodically refreshes the node's heartbeat in Redis.
/// If this service stops (node crashes), the Redis TTL will expire and the node
/// is automatically removed from the network - implementing self-healing discovery.
/// </summary>
public class HeartbeatBackgroundService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<HeartbeatBackgroundService> _logger;
    private readonly IConfiguration _configuration;
    private static readonly TimeSpan HeartbeatInterval = TimeSpan.FromSeconds(10);

    public HeartbeatBackgroundService(
        IServiceProvider serviceProvider,
        ILogger<HeartbeatBackgroundService> logger,
        IConfiguration configuration)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        _configuration = configuration;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var nodeId = _configuration["Node:Id"];

        if (string.IsNullOrEmpty(nodeId))
        {
            _logger.LogWarning("No Node:Id configured. Heartbeat service will not run until a node is registered.");
            
            // Wait for a node to be registered
            while (!stoppingToken.IsCancellationRequested)
            {
                nodeId = _configuration["Node:Id"];
                if (!string.IsNullOrEmpty(nodeId))
                    break;
                    
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }

        _logger.LogInformation("Heartbeat service started for node: {NodeId}", nodeId);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var registry = scope.ServiceProvider.GetRequiredService<INodeRegistryService>();
                
                await registry.RefreshHeartbeatAsync(nodeId!);
                _logger.LogDebug("Heartbeat sent for node: {NodeId}", nodeId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send heartbeat for node: {NodeId}", nodeId);
            }

            await Task.Delay(HeartbeatInterval, stoppingToken);
        }

        _logger.LogInformation("Heartbeat service stopped for node: {NodeId}", nodeId);
    }
}
