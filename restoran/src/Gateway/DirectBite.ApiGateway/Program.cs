using Ocelot.DependencyInjection;
using Ocelot.Middleware;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenAnyIP(5000);
});

// --- Ocelot Configuration ---
var isDocker = Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER") == "true";
var ocelotFile = isDocker ? "ocelot.json" : "ocelot.local.json";
builder.Configuration.AddJsonFile(ocelotFile, optional: false, reloadOnChange: true);
builder.Services.AddOcelot();


// --- CORS ---
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader();
    });
});

// --- Swagger ---
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new()
    {
        Title = "DirectBite API Gateway",
        Version = "v1",
        Description = "Unified entry point for the DirectBite Restaurant Node. Routes requests to internal microservices."
    });
});

var app = builder.Build();

app.UseCors();

app.UseSwagger();
app.UseSwaggerUI();

app.UseDefaultFiles();
app.UseStaticFiles();

// Gateway info endpoint moved to avoid index.html routing conflicts
app.MapGet("/api/gateway/info", () => Results.Ok(new
{
    service = "DirectBite API Gateway",
    version = "1.0.0",
    description = "Unified entry point for the DirectBite Restaurant Node",
    routes = new
    {
        discovery = "/api/discovery/**",
        catalog = "/api/catalog/**",
        orders = "/api/orders/**",
        websocket = "/ws/track/**"
    }
}));

app.MapGet("/api/gateway/health", () => Results.Ok(new
{
    status = "Healthy",
    gateway = "DirectBite API Gateway",
    timestamp = DateTime.UtcNow
}));

await app.UseOcelot();

app.Run();

