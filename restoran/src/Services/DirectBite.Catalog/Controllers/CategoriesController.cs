using DirectBite.Catalog.Models;
using DirectBite.Catalog.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace DirectBite.Catalog.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CategoriesController : ControllerBase
{
    private readonly ICategoryRepository _categoryRepo;

    public CategoriesController(ICategoryRepository categoryRepo)
        => _categoryRepo = categoryRepo;

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Category>>> GetAll()
        => Ok(await _categoryRepo.GetAllAsync());

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<Category>> GetById(Guid id)
    {
        var cat = await _categoryRepo.GetByIdAsync(id);
        return cat == null ? NotFound() : Ok(cat);
    }

    [HttpPost]
    public async Task<ActionResult<Category>> Create([FromBody] Category category)
    {
        var created = await _categoryRepo.CreateAsync(category);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<Category>> Update(Guid id, [FromBody] Category category)
    {
        var updated = await _categoryRepo.UpdateAsync(id, category);
        return updated == null ? NotFound() : Ok(updated);
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Delete(Guid id)
    {
        var deleted = await _categoryRepo.DeleteAsync(id);
        return deleted ? NoContent() : NotFound();
    }
}
