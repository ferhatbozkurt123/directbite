using DirectBite.Catalog.Models;
using DirectBite.Catalog.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace DirectBite.Catalog.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly IProductRepository _productRepo;

    public ProductsController(IProductRepository productRepo)
        => _productRepo = productRepo;

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Product>>> GetAll([FromQuery] Guid? categoryId)
        => Ok(await _productRepo.GetAllAsync(categoryId));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<Product>> GetById(Guid id)
    {
        var product = await _productRepo.GetByIdAsync(id);
        return product == null ? NotFound() : Ok(product);
    }

    [HttpPost]
    public async Task<ActionResult<Product>> Create([FromBody] Product product)
    {
        var created = await _productRepo.CreateAsync(product);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<Product>> Update(Guid id, [FromBody] Product product)
    {
        var updated = await _productRepo.UpdateAsync(id, product);
        return updated == null ? NotFound() : Ok(updated);
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Delete(Guid id)
    {
        var deleted = await _productRepo.DeleteAsync(id);
        return deleted ? NoContent() : NotFound();
    }

    [HttpGet("search")]
    public async Task<ActionResult<IEnumerable<Product>>> Search([FromQuery] string q)
        => Ok(await _productRepo.SearchAsync(q ?? ""));

    [HttpPatch("{id:guid}/stock")]
    public async Task<ActionResult> UpdateStock(Guid id, [FromBody] StockUpdateRequest request)
    {
        var result = await _productRepo.UpdateStockAsync(id, request.QuantityChange);
        return result ? Ok(new { message = "Stock updated." }) : NotFound();
    }
}

public record StockUpdateRequest(int QuantityChange);
