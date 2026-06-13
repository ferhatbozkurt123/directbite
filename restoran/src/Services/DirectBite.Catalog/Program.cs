using DirectBite.Catalog.Data;
using DirectBite.Catalog.GrpcServices;
using DirectBite.Catalog.Repositories;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// --- Configure Kestrel for HTTP + gRPC ---
builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenAnyIP(5002); // REST API (HTTP/1.1)
    options.ListenAnyIP(5012, o => o.Protocols = Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http2); // gRPC (HTTP/2)
});

// --- PostgreSQL or SQLite with EF Core ---
var connectionString = builder.Configuration.GetConnectionString("CatalogDb")
    ?? "Host=localhost;Port=5432;Database=directbite_catalog;Username=directbite;Password=directbite_pass";

bool usePostgres = false;
try
{
    var connBuilder = new Npgsql.NpgsqlConnectionStringBuilder(connectionString)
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

builder.Services.AddDbContext<CatalogDbContext>(options =>
{
    if (usePostgres)
    {
        options.UseNpgsql(connectionString);
    }
    else
    {
        options.UseSqlite("Data Source=catalog.db");
    }
});


// --- Repositories ---
builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();
builder.Services.AddScoped<IProductRepository, ProductRepository>();

// --- gRPC ---
builder.Services.AddGrpc();

// --- Controllers & Swagger ---
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new()
    {
        Title = "DirectBite Catalog Service",
        Version = "v1",
        Description = "Menu & Catalog Management for the DirectBite restaurant node."
    });
});

// --- CORS ---
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
});

var app = builder.Build();

// --- Auto-migrate database ---
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
    if (db.Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
    {
        db.Database.EnsureCreated();
        Console.WriteLine(">>> Catalog Database initialized with SQLite (EnsureCreated)");
    }
    else
    {
        db.Database.Migrate();
        Console.WriteLine(">>> Catalog Database initialized with PostgreSQL (Migrate)");
    }
}


// --- Middleware Pipeline ---
app.UseSwagger();
app.UseSwaggerUI();
app.UseCors();
app.MapControllers();
app.MapGrpcService<CatalogGrpcService>();

app.MapGet("/", () => Results.Ok(new
{
    service = "DirectBite Catalog & Menu Management Service",
    version = "1.0.0",
    documentation = "/swagger"
}));

app.Run();
