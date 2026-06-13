using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DirectBite.Catalog.Models;

/// <summary>
/// Represents a menu product/item with pricing, stock, and preparation details.
/// </summary>
public class Product
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid CategoryId { get; set; }

    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Description { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal Price { get; set; }

    [MaxLength(500)]
    public string? ImageUrl { get; set; }

    public bool IsAvailable { get; set; } = true;

    /// <summary>
    /// Stock quantity. -1 means unlimited stock.
    /// </summary>
    public int StockQuantity { get; set; } = -1;

    [MaxLength(1000)]
    public string? Ingredients { get; set; }

    public int PreparationTimeMinutes { get; set; } = 15;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation property
    [ForeignKey(nameof(CategoryId))]
    public Category? Category { get; set; }
}
