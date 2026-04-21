using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ArtAuction.Core.DTOs;
using ArtAuction.Core.Models;
using ArtAuction.Infrastructure.Data;

namespace ArtAuction.API.Controllers;

[ApiController]
[Route("api/watchlist")]
[Authorize(Roles = "Admin, Artist, Buyer")]
public class WatchlistController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public WatchlistController(AppDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    /// <summary>
    /// Get own watchlist
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetWatchlist()
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var watchlistItems = await _context.WatchlistItems
            .Where(w => w.BuyerId == userId)
            .Include(w => w.Artwork)
            .ThenInclude(a => a.Artist)
            .Include(w => w.Artwork.Category)
            .Include(w => w.Artwork.Images)
            .Select(w => new WatchlistItemDto
            {
                Id = w.Id,
                ArtworkId = w.ArtworkId,
                AddedAt = w.AddedAt,
                Artwork = w.Artwork == null ? null : new ArtworkDto
                {
                    Id = w.Artwork.Id,
                    Title = w.Artwork.Title,
                    Description = w.Artwork.Description,
                    InitialPrice = w.Artwork.InitialPrice,
                    BuyNowPrice = w.Artwork.BuyNowPrice,
                    CurrentHighestBid = w.Artwork.CurrentHighestBid,
                    Status = w.Artwork.Status,
                    AuctionStartTime = w.Artwork.AuctionStartTime,
                    AuctionEndTime = w.Artwork.AuctionEndTime,
                    CreatedAt = w.Artwork.CreatedAt,
                    ArtistId = w.Artwork.ArtistId,
                    Artist = w.Artwork.Artist == null ? null : new ArtistDto
                    {
                        Id = w.Artwork.Artist.Id,
                        Username = w.Artwork.Artist.UserName ?? string.Empty,
                        ProfileImage = w.Artwork.Artist.ProfileImage
                    },
                    Category = w.Artwork.Category == null ? null : new CategoryDto { Id = w.Artwork.Category.Id, Name = w.Artwork.Category.Name },
                    Images = w.Artwork.Images.OrderBy(ai => ai.SortOrder).Select(ai => new ArtworkImageDto
                    {
                        Id = ai.Id,
                        ImageUrl = ai.ImageUrl,
                        SortOrder = ai.SortOrder
                    }).ToList()
                }
            })
            .OrderByDescending(w => w.AddedAt)
            .ToListAsync();

        return Ok(watchlistItems);
    }

    /// <summary>
    /// Add artwork to watchlist
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> AddToWatchlist([FromBody] AddToWatchlistRequest request)
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var artwork = await _context.Artworks.FindAsync(request.ArtworkId);
        if (artwork == null)
            return NotFound(new { message = "Artwork not found" });

        var existingItem = await _context.WatchlistItems
            .FirstOrDefaultAsync(w => w.BuyerId == userId && w.ArtworkId == request.ArtworkId);

        if (existingItem != null)
            return BadRequest(new { message = "Artwork already in watchlist" });

        var watchlistItem = new WatchlistItem
        {
            BuyerId = userId,
            ArtworkId = request.ArtworkId,
            AddedAt = DateTime.UtcNow
        };

        _context.WatchlistItems.Add(watchlistItem);
        await _context.SaveChangesAsync();

        return Ok(new { message = "Artwork added to watchlist" });
    }

    /// <summary>
    /// Remove from watchlist
    /// </summary>
    [HttpDelete("{artworkId}")]
    public async Task<IActionResult> RemoveFromWatchlist(Guid artworkId)
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var watchlistItem = await _context.WatchlistItems
            .FirstOrDefaultAsync(w => w.BuyerId == userId && w.ArtworkId == artworkId);

        if (watchlistItem == null)
            return NotFound(new { message = "Item not found in watchlist" });

        _context.WatchlistItems.Remove(watchlistItem);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}
