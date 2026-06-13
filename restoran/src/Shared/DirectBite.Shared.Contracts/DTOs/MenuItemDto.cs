namespace DirectBite.Shared.Contracts.DTOs;

/// <summary>
/// Data transfer object for a menu item (product) with category information.
/// </summary>
public record MenuItemDto
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public decimal Price { get; init; }
    public string? ImageUrl { get; init; }
    public bool IsAvailable { get; init; }
    public string CategoryName { get; init; } = string.Empty;
    public Guid CategoryId { get; init; }
    public string? Ingredients { get; init; }
    public int PreparationTimeMinutes { get; init; }
}
