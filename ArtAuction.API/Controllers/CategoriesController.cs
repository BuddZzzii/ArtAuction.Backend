using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ArtAuction.Core.DTOs;
using ArtAuction.Infrastructure.Data;

namespace ArtAuction.API.Controllers;

[ApiController]
[Route("api/categories")]
public class CategoriesController : ControllerBase
{
    private readonly AppDbContext _context;

    public CategoriesController(AppDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Get all artwork categories
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetCategories()
    {
        var categories = await _context.Categories
            .Select(c => new CategoryDto { Id = c.Id, Name = c.Name })
            .ToListAsync();

        return Ok(categories);
    }
}

[ApiController]
[Route("api/tags")]
public class TagsController : ControllerBase
{
    private readonly AppDbContext _context;

    public TagsController(AppDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Get all artwork tags
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetTags()
    {
        var tags = await _context.Tags
            .Select(t => new TagDto { Id = t.Id, Name = t.Name })
            .ToListAsync();

        return Ok(tags);
    }
}
