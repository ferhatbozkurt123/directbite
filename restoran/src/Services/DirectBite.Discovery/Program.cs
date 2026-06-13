using DirectBite.Discovery.BackgroundServices;
using DirectBite.Discovery.Services;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

// --- Configure Kestrel ---
builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenAnyIP(5001); // HTTP
});

// --- Redis Connection with Standalone Fallback ---
var redisConnection = builder.Configuration.GetConnectionString("Redis") ?? "localhost:6379";
try
{
    var options = StackExchange.Redis.ConfigurationOptions.Parse(redisConnection);
    options.ConnectTimeout = 2000; // 2 seconds fast fail
    options.AbortOnConnectFail = true;
    var redis = StackExchange.Redis.ConnectionMultiplexer.Connect(options);
    builder.Services.AddSingleton<IConnectionMultiplexer>(redis);
    builder.Services.AddScoped<INodeRegistryService, NodeRegistryService>();
    Console.WriteLine(">>> Discovery Service: Connected to Redis. Using Distributed Node Registry.");
}
catch (Exception)
{
    builder.Services.AddScoped<INodeRegistryService, InMemoryNodeRegistryService>();
    Console.WriteLine(">>> Discovery Service: Redis is offline. Falling back to Standalone In-Memory Node Registry.");
}

builder.Services.AddHostedService<HeartbeatBackgroundService>();


// --- Controllers & Swagger ---
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() 
    { 
        Title = "DirectBite Discovery Service", 
        Version = "v1",
        Description = "P2P Node Discovery & Registry for the DirectBite decentralized food delivery network."
    });
});

// --- CORS ---
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader();
    });
});

var app = builder.Build();

// --- Middleware Pipeline ---
app.UseSwagger();
app.UseSwaggerUI();
app.UseCors();
app.MapControllers();

app.MapGet("/", () => Results.Ok(new
{
    service = "DirectBite Node Discovery & Registry Service",
    version = "1.0.0",
    documentation = "/swagger",
    status = "Online"
}));

app.Run();
