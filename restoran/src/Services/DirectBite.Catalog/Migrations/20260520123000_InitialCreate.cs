using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace DirectBite.Catalog.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Categories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    DisplayOrder = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Categories", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Products",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CategoryId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    Price = table.Column<decimal>(type: "numeric(10,2)", nullable: false),
                    ImageUrl = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    IsAvailable = table.Column<bool>(type: "boolean", nullable: false),
                    StockQuantity = table.Column<int>(type: "integer", nullable: false),
                    Ingredients = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    PreparationTimeMinutes = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Products", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Products_Categories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "Categories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Categories",
                columns: new[] { "Id", "CreatedAt", "Description", "DisplayOrder", "IsActive", "Name", "UpdatedAt" },
                values: new object[,]
                {
                    { new Guid("a1b2c3d4-e5f6-7890-abcd-ef1234567890"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Lezzetli başlangıç tabakları", 1, true, "Başlangıçlar", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("b2c3d4e5-f6a7-8901-bcde-f12345678901"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Özel şef menüsü ana yemekler", 2, true, "Ana Yemekler", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("c3d4e5f6-a7b8-9012-cdef-123456789012"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Ev yapımı tatlılar", 3, true, "Tatlılar", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("d4e5f6a7-b8c9-0123-defa-234567890123"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Sıcak ve soğuk içecekler", 4, true, "İçecekler", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) }
                });

            migrationBuilder.InsertData(
                table: "Products",
                columns: new[] { "Id", "CategoryId", "CreatedAt", "Description", "ImageUrl", "Ingredients", "IsAvailable", "Name", "PreparationTimeMinutes", "Price", "StockQuantity", "UpdatedAt" },
                values: new object[,]
                {
                    { new Guid("11111111-1111-1111-1111-111111111101"), new Guid("a1b2c3d4-e5f6-7890-abcd-ef1234567890"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Geleneksel Türk mercimek çorbası, limon ve ekmek ile servis edilir", null, "Kırmızı mercimek, soğan, havuç, patates, domates salçası", true, "Mercimek Çorbası", 5, 45.00m, -1, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("11111111-1111-1111-1111-111111111102"), new Guid("a1b2c3d4-e5f6-7890-abcd-ef1234567890"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Nohut ezmesi, tahin, zeytinyağı ve baharatlar", null, "Nohut, tahin, limon suyu, sarımsak, zeytinyağı", true, "Humus", 3, 55.00m, -1, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("11111111-1111-1111-1111-111111111103"), new Guid("a1b2c3d4-e5f6-7890-abcd-ef1234567890"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Çıtır yufka içinde beyaz peynir ve maydanoz", null, "Yufka, beyaz peynir, maydanoz", true, "Sigara Böreği", 10, 65.00m, 50, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("22222222-2222-2222-2222-222222222201"), new Guid("b2c3d4e5-f6a7-8901-bcde-f12345678901"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "El çekilmiş acılı kuzu kıyma kebabı, lavaş ve közlenmiş sebzeler ile", null, "Kuzu kıyma, acı biber, soğan, maydanoz, baharat", true, "Adana Kebap", 20, 180.00m, -1, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("22222222-2222-2222-2222-222222222202"), new Guid("b2c3d4e5-f6a7-8901-bcde-f12345678901"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "İnce döner dilimler üzerine tereyağı ve yoğurtlu domates sosu", null, "Dana döner, pide, tereyağı, yoğurt, domates sosu", true, "Iskender Kebap", 15, 200.00m, -1, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("22222222-2222-2222-2222-222222222203"), new Guid("b2c3d4e5-f6a7-8901-bcde-f12345678901"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Kuzu pirzola, tavuk kanat, köfte ve Adana kebap tabağı", null, "Kuzu pirzola, tavuk kanat, köfte, Adana kebap, pilav, salata", true, "Karışık Izgara", 25, 280.00m, -1, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("22222222-2222-2222-2222-222222222204"), new Guid("b2c3d4e5-f6a7-8901-bcde-f12345678901"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Fırında kapalı kıymalı pide, tereyağı ile", null, "Pide hamuru, kıyma, soğan, biber, domates, tereyağı", true, "Pide (Kapalı Kıymalı)", 18, 120.00m, -1, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("33333333-3333-3333-3333-333333333301"), new Guid("c3d4e5f6-a7b8-9012-cdef-123456789012"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Sıcak servis edilen peynirli künefe, antep fıstığı ile", null, "Kadayıf, peynir, şerbet, antep fıstığı", true, "Künefe", 12, 95.00m, 20, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("33333333-3333-3333-3333-333333333302"), new Guid("c3d4e5f6-a7b8-9012-cdef-123456789012"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Geleneksel Antep baklavası, 40 kat yufka", null, "Yufka, antep fıstığı, tereyağı, şerbet", true, "Baklava", 3, 110.00m, 30, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("44444444-4444-4444-4444-444444444401"), new Guid("d4e5f6a7-b8c9-0123-defa-234567890123"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Ev yapımı taze ayran", null, "Yoğurt, su, tuz", true, "Ayran", 1, 20.00m, -1, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("44444444-4444-4444-4444-444444444402"), new Guid("d4e5f6a7-b8c9-0123-defa-234567890123"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Demli Türk çayı, ince belli bardakta", null, "Çay", true, "Türk Çayı", 2, 15.00m, -1, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("44444444-4444-4444-4444-444444444403"), new Guid("d4e5f6a7-b8c9-0123-defa-234567890123"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Geleneksel Türk kahvesi, lokum ile servis", null, "Türk kahvesi, su", true, "Türk Kahvesi", 5, 35.00m, -1, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Categories_DisplayOrder",
                table: "Categories",
                column: "DisplayOrder");

            migrationBuilder.CreateIndex(
                name: "IX_Categories_Name",
                table: "Categories",
                column: "Name");

            migrationBuilder.CreateIndex(
                name: "IX_Products_CategoryId",
                table: "Products",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_Products_IsAvailable",
                table: "Products",
                column: "IsAvailable");

            migrationBuilder.CreateIndex(
                name: "IX_Products_Name",
                table: "Products",
                column: "Name");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Products");

            migrationBuilder.DropTable(
                name: "Categories");
        }
    }
}
