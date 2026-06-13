using DirectBite.Order.Data;
using DirectBite.Order.GrpcServices;
using DirectBite.Order.Services;
using MassTransit;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// --- Configure Kestrel ---
builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenAnyIP(5003); // REST
    options.ListenAnyIP(5013, o => o.Protocols = Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http2); // gRPC
});

// --- PostgreSQL or SQLite with EF Core ---
var connStr = builder.Configuration.GetConnectionString("OrderDb")
    ?? "Host=localhost;Port=5433;Database=directbite_order;Username=directbite;Password=directbite_pass";

bool usePostgres = false;
try
{
    var connBuilder = new Npgsql.NpgsqlConnectionStringBuilder(connStr)
    {
        Timeout = 2 // 2 seconds timeout
    };
    using var conn = new Npgsql.NpgsqlConnection(connBuilder.ConnectionString);
    conn.Open();
    usePostgres = true;
}
catch
{
    usePostgres = false;
}

builder.Services.AddDbContext<OrderDbContext>(options =>
{
    if (usePostgres)
    {
        options.UseNpgsql(connStr);
    }
    else
    {
        options.UseSqlite("Data Source=order.db");
    }
});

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
        Console.WriteLine(">>> Order Service: Connected to RabbitMQ. Using Async Event Bus.");
    }
    else
    {
        x.UsingInMemory((context, cfg) =>
        {
            cfg.ConfigureEndpoints(context);
        });
        Console.WriteLine(">>> Order Service: RabbitMQ offline. Using Standalone In-Memory Bus.");
    }
});


// --- Services ---
builder.Services.AddScoped<IOrderService, OrderService>();

// --- gRPC ---
builder.Services.AddGrpc();
builder.Services.AddGrpcClient<DirectBite.Shared.Protos.CatalogGrpc.CatalogGrpcClient>(o =>
{
    o.Address = new Uri(builder.Configuration["CatalogService:GrpcUrl"] ?? "http://localhost:5012");
});


// --- Controllers & Swagger ---
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(
        new System.Text.Json.Serialization.JsonStringEnumConverter()));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new()
    {
        Title = "DirectBite Order Service",
        Version = "v1",
        Description = "Order Orchestrator for the DirectBite restaurant node."
    });
});

// --- CORS ---
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader()));

var app = builder.Build();

// --- Auto-migrate ---
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
    if (db.Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
    {
        db.Database.EnsureCreated();
        Console.WriteLine(">>> Order Database initialized with SQLite (EnsureCreated)");
    }
    else
    {
        db.Database.Migrate();
        Console.WriteLine(">>> Order Database initialized with PostgreSQL (Migrate)");
    }
}


app.UseSwagger();
app.UseSwaggerUI();
app.UseCors();
app.MapControllers();
app.MapGrpcService<OrderGrpcService>();

app.MapGet("/", () => Results.Ok(new
{
    service = "DirectBite Order Service Orchestrator",
    version = "1.0.0",
    documentation = "/swagger"
}));

app.Run();
