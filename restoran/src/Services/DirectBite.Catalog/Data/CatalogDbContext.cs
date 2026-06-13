using DirectBite.Catalog.Models;
using Microsoft.EntityFrameworkCore;

namespace DirectBite.Catalog.Data;

/// <summary>
/// Entity Framework Core DbContext for the Catalog microservice.
/// Owns a dedicated PostgreSQL database for menu data.
/// </summary>
public class CatalogDbContext : DbContext
{
    public CatalogDbContext(DbContextOptions<CatalogDbContext> options) : base(options) { }

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Category configuration
        modelBuilder.Entity<Category>(entity =>
        {
            entity.HasIndex(e => e.Name);
            entity.HasIndex(e => e.DisplayOrder);
            
            entity.HasMany(e => e.Products)
                .WithOne(p => p.Category)
                .HasForeignKey(p => p.CategoryId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Product configuration
        modelBuilder.Entity<Product>(entity =>
        {
            entity.HasIndex(e => e.Name);
            entity.HasIndex(e => e.CategoryId);
            entity.HasIndex(e => e.IsAvailable);
            
            entity.Property(e => e.Price)
                .HasColumnType("decimal(10,2)");
        });

        // Seed data - Demo restaurant menu
        SeedData(modelBuilder);
    }

    private static void SeedData(ModelBuilder modelBuilder)
    {
        // Categories
        var startersId = Guid.Parse("a1b2c3d4-e5f6-7890-abcd-ef1234567890");
        var mainCoursesId = Guid.Parse("b2c3d4e5-f6a7-8901-bcde-f12345678901");
        var dessertsId = Guid.Parse("c3d4e5f6-a7b8-9012-cdef-123456789012");
        var beveragesId = Guid.Parse("d4e5f6a7-b8c9-0123-defa-234567890123");

        modelBuilder.Entity<Category>().HasData(
            new Category
            {
                Id = startersId, Name = "Başlangıçlar", 
                Description = "Lezzetli başlangıç tabakları", DisplayOrder = 1,
                CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                UpdatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new Category
            {
                Id = mainCoursesId, Name = "Ana Yemekler", 
                Description = "Özel şef menüsü ana yemekler", DisplayOrder = 2,
                CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                UpdatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new Category
            {
                Id = dessertsId, Name = "Tatlılar", 
                Description = "Ev yapımı tatlılar", DisplayOrder = 3,
                CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                UpdatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new Category
            {
                Id = beveragesId, Name = "İçecekler", 
                Description = "Sıcak ve soğuk içecekler", DisplayOrder = 4,
                CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                UpdatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            }
        );

        // Products - Starters
        modelBuilder.Entity<Product>().HasData(
            new Product
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111101"),
                CategoryId = startersId, Name = "Mercimek Çorbası",
                Description = "Geleneksel Türk mercimek çorbası, limon ve ekmek ile servis edilir",
                Price = 45.00m, IsAvailable = true, StockQuantity = -1,
                Ingredients = "Kırmızı mercimek, soğan, havuç, patates, domates salçası",
                PreparationTimeMinutes = 5,
                CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                UpdatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new Product
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111102"),
                CategoryId = startersId, Name = "Humus",
                Description = "Nohut ezmesi, tahin, zeytinyağı ve baharatlar",
                Price = 55.00m, IsAvailable = true, StockQuantity = -1,
                Ingredients = "Nohut, tahin, limon suyu, sarımsak, zeytinyağı",
                PreparationTimeMinutes = 3,
                CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                UpdatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new Product
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111103"),
                CategoryId = startersId, Name = "Sigara Böreği",
                Description = "Çıtır yufka içinde beyaz peynir ve maydanoz",
                Price = 65.00m, IsAvailable = true, StockQuantity = 50,
                Ingredients = "Yufka, beyaz peynir, maydanoz",
                PreparationTimeMinutes = 10,
                CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                UpdatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            }
        );

        // Products - Main Courses
        modelBuilder.Entity<Product>().HasData(
            new Product
            {
                Id = Guid.Parse("22222222-2222-2222-2222-222222222201"),
                CategoryId = mainCoursesId, Name = "Adana Kebap",
                Description = "El çekilmiş acılı kuzu kıyma kebabı, lavaş ve közlenmiş sebzeler ile",
                Price = 180.00m, IsAvailable = true, StockQuantity = -1,
                Ingredients = "Kuzu kıyma, acı biber, soğan, maydanoz, baharat",
                PreparationTimeMinutes = 20,
                CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                UpdatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new Product
            {
                Id = Guid.Parse("22222222-2222-2222-2222-222222222202"),
                CategoryId = mainCoursesId, Name = "Iskender Kebap",
                Description = "İnce döner dilimler üzerine tereyağı ve yoğurtlu domates sosu",
                Price = 200.00m, IsAvailable = true, StockQuantity = -1,
                Ingredients = "Dana döner, pide, tereyağı, yoğurt, domates sosu",
                PreparationTimeMinutes = 15,
                CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                UpdatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new Product
            {
                Id = Guid.Parse("22222222-2222-2222-2222-222222222203"),
                CategoryId = mainCoursesId, Name = "Karışık Izgara",
                Description = "Kuzu pirzola, tavuk kanat, köfte ve Adana kebap tabağı",
                Price = 280.00m, IsAvailable = true, StockQuantity = -1,
                Ingredients = "Kuzu pirzola, tavuk kanat, köfte, Adana kebap, pilav, salata",
                PreparationTimeMinutes = 25,
                CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                UpdatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new Product
            {
                Id = Guid.Parse("22222222-2222-2222-2222-222222222204"),
                CategoryId = mainCoursesId, Name = "Pide (Kapalı Kıymalı)",
                Description = "Fırında kapalı kıymalı pide, tereyağı ile",
                Price = 120.00m, IsAvailable = true, StockQuantity = -1,
                Ingredients = "Pide hamuru, kıyma, soğan, biber, domates, tereyağı",
                PreparationTimeMinutes = 18,
                CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                UpdatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            }
        );

        // Products - Desserts
        modelBuilder.Entity<Product>().HasData(
            new Product
            {
                Id = Guid.Parse("33333333-3333-3333-3333-333333333301"),
                CategoryId = dessertsId, Name = "Künefe",
                Description = "Sıcak servis edilen peynirli künefe, antep fıstığı ile",
                Price = 95.00m, IsAvailable = true, StockQuantity = 20,
                Ingredients = "Kadayıf, peynir, şerbet, antep fıstığı",
                PreparationTimeMinutes = 12,
                CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                UpdatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new Product
            {
                Id = Guid.Parse("33333333-3333-3333-3333-333333333302"),
                CategoryId = dessertsId, Name = "Baklava",
                Description = "Geleneksel Antep baklavası, 40 kat yufka",
                Price = 110.00m, IsAvailable = true, StockQuantity = 30,
                Ingredients = "Yufka, antep fıstığı, tereyağı, şerbet",
                PreparationTimeMinutes = 3,
                CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                UpdatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            }
        );

        // Products - Beverages
        modelBuilder.Entity<Product>().HasData(
            new Product
            {
                Id = Guid.Parse("44444444-4444-4444-4444-444444444401"),
                CategoryId = beveragesId, Name = "Ayran",
                Description = "Ev yapımı taze ayran",
                Price = 20.00m, IsAvailable = true, StockQuantity = -1,
                Ingredients = "Yoğurt, su, tuz",
                PreparationTimeMinutes = 1,
                CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                UpdatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new Product
            {
                Id = Guid.Parse("44444444-4444-4444-4444-444444444402"),
                CategoryId = beveragesId, Name = "Türk Çayı",
                Description = "Demli Türk çayı, ince belli bardakta",
                Price = 15.00m, IsAvailable = true, StockQuantity = -1,
                Ingredients = "Çay",
                PreparationTimeMinutes = 2,
                CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                UpdatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new Product
            {
                Id = Guid.Parse("44444444-4444-4444-4444-444444444403"),
                CategoryId = beveragesId, Name = "Türk Kahvesi",
                Description = "Geleneksel Türk kahvesi, lokum ile servis",
                Price = 35.00m, IsAvailable = true, StockQuantity = -1,
                Ingredients = "Türk kahvesi, su",
                PreparationTimeMinutes = 5,
                CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                UpdatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            }
        );
    }
}
