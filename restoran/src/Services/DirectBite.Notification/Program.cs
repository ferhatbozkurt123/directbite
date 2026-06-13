using DirectBite.Notification.Consumers;
using DirectBite.Notification.Middleware;
using DirectBite.Notification.Services;
using MassTransit;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenAnyIP(5004);
});

// --- WebSocket Connection Manager (Singleton) ---
builder.Services.AddSingleton<WebSocketConnectionManager>();

// --- MassTransit + RabbitMQ with Standalone Fallback ---
bool useRabbitMq = false;
try
{
    var rabbitHost = builder.Configuration["RabbitMQ:Host"] ?? "localhost";
    var factory = new RabbitMQ.Client.ConnectionFactory
    {
        HostName = rabbitHost,
        UserName = builder.Configuration["RabbitMQ:Username"] ?? "guest",
        Password = builder.Configuration["RabbitMQ:Password"] ?? "guest",
        RequestedConnectionTimeout = TimeSpan.FromSeconds(2) // Fast fail
    };
    using (var testConn = factory.CreateConnection())
    {
        useRabbitMq = true;
    }
}
catch
{
    useRabbitMq = false;
}

builder.Services.AddMassTransit(x =>
{
    x.AddConsumer<OrderPlacedConsumer>();
    x.AddConsumer<OrderStatusChangedConsumer>();

    if (useRabbitMq)
    {
        x.UsingRabbitMq((context, cfg) =>
        {
            var rabbitHost = builder.Configuration["RabbitMQ:Host"] ?? "localhost";
            cfg.Host(rabbitHost, "/", h =>
            {
                h.Username(builder.Configuration["RabbitMQ:Username"] ?? "guest");
                h.Password(builder.Configuration["RabbitMQ:Password"] ?? "guest");
            });
            cfg.ConfigureEndpoints(context);
        });
        Console.WriteLine(">>> Notification Service: Connected to RabbitMQ. Using Async Event Bus.");
    }
    else
    {
        x.UsingInMemory((context, cfg) =>
        {
            cfg.ConfigureEndpoints(context);
        });
        Console.WriteLine(">>> Notification Service: RabbitMQ offline. Using Standalone In-Memory Bus.");
    }
});

var app = builder.Build();

// --- WebSocket Support ---
app.UseWebSockets(new WebSocketOptions
{
    KeepAliveInterval = TimeSpan.FromSeconds(30)
});

app.UseMiddleware<WebSocketMiddleware>();

// Custom payload record for direct HTTP notifications
app.MapPost("/api/notifications/publish", async (
    [Microsoft.AspNetCore.Mvc.FromBody] NotificationPayload payload,
    WebSocketConnectionManager connectionManager) =>
{
    if (payload.Type == "ORDER_PLACED" || payload.Type == "NEW_ORDER_ALERT")
    {
        // Broadcast notification to restaurant dashboard
        await connectionManager.BroadcastAsync(new
        {
            type = "NEW_ORDER_ALERT",
            payload = payload.Payload
        });
    }
    else if (payload.Type == "ORDER_STATUS_UPDATE")
    {
        // Send to specific order tracking page
        await connectionManager.SendToOrderAsync(payload.OrderId, new
        {
            type = "ORDER_STATUS_UPDATE",
            payload = payload.Payload
        });
    }
    return Results.Ok();
});

// --- Health & Info Endpoints ---
app.MapGet("/", (WebSocketConnectionManager mgr) => Results.Ok(new
{
    service = "DirectBite Notification Service",
    version = "1.0.0",
    activeConnections = mgr.GetActiveConnectionCount(),
    websocketEndpoint = "/ws/track/{orderId}",
    busType = useRabbitMq ? "RabbitMQ" : "InMemory"
}));

app.MapGet("/health", (WebSocketConnectionManager mgr) => Results.Ok(new
{
    status = "Healthy",
    activeConnections = mgr.GetActiveConnectionCount(),
    timestamp = DateTime.UtcNow
}));

app.Run();

public record NotificationPayload(string Type, string OrderId, object Payload);

