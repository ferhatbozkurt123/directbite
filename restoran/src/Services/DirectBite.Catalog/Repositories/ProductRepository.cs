using DirectBite.Catalog.Models;
using DirectBite.Catalog.Data;
using Microsoft.EntityFrameworkCore;

namespace DirectBite.Catalog.Repositories;

public interface IProductRepository
{
    Task<IEnumerable<Product>> GetAllAsync(Guid? categoryId = null);
    Task<Product?> GetByIdAsync(Guid id);
    Task<IEnumerable<Product>> GetByIdsAsync(IEnumerable<Guid> ids);
    Task<Product> CreateAsync(Product product);
    Task<Product?> UpdateAsync(Guid id, Product product);
    Task<bool> DeleteAsync(Guid id);
    Task<bool> UpdateStockAsync(Guid id, int quantityChange);
    Task<IEnumerable<Product>> SearchAsync(string query);
}

public class ProductRepository : IProductRepository
{
    private readonly CatalogDbContext _context;

    public ProductRepository(CatalogDbContext context) => _context = context;

    public async Task<IEnumerable<Product>> GetAllAsync(Guid? categoryId = null)
    {
        var query = _context.Products
            .Include(p => p.Category)
            .AsQueryable();

        if (categoryId.HasValue)
            query = query.Where(p => p.CategoryId == categoryId.Value);

        return await query.OrderBy(p => p.Name).ToListAsync();
    }

    public async Task<Product?> GetByIdAsync(Guid id)
    {
        return await _context.Products
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task<IEnumerable<Product>> GetByIdsAsync(IEnumerable<Guid> ids)
    {
        return await _context.Products
            .Include(p => p.Category)
            .Where(p => ids.Contains(p.Id))
            .ToListAsync();
    }

    public async Task<Product> CreateAsync(Product product)
    {
        product.Id = Guid.NewGuid();
        product.CreatedAt = DateTime.UtcNow;
        product.UpdatedAt = DateTime.UtcNow;
        _context.Products.Add(product);
        await _context.SaveChangesAsync();
        return product;
    }

    public async Task<Product?> UpdateAsync(Guid id, Product updated)
    {
        var product = await _context.Products.FindAsync(id);
        if (product == null) return null;

        product.Name = updated.Name;
        product.Description = updated.Description;
        product.Price = updated.Price;
        product.ImageUrl = updated.ImageUrl;
        product.IsAvailable = updated.IsAvailable;
        product.StockQuantity = updated.StockQuantity;
        product.Ingredients = updated.Ingredients;
        product.PreparationTimeMinutes = updated.PreparationTimeMinutes;
        product.CategoryId = updated.CategoryId;
        product.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return product;
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var product = await _context.Products.FindAsync(id);
        if (product == null) return false;

        _context.Products.Remove(product);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> UpdateStockAsync(Guid id, int quantityChange)
    {
        var product = await _context.Products.FindAsync(id);
        if (product == null) return false;
        if (product.StockQuantity == -1) return true; // Unlimited stock

        product.StockQuantity += quantityChange;
        if (product.StockQuantity < 0) product.StockQuantity = 0;
        product.IsAvailable = product.StockQuantity > 0;
        product.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<IEnumerable<Product>> SearchAsync(string query)
    {
        return await _context.Products
            .Include(p => p.Category)
            .Where(p => p.Name.Contains(query) || 
                       (p.Description != null && p.Description.Contains(query)) ||
                       (p.Ingredients != null && p.Ingredients.Contains(query)))
            .ToListAsync();
    }
}
