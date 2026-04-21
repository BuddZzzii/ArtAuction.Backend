using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ArtAuction.Core.DTOs;
using ArtAuction.Core.Models;
using ArtAuction.Infrastructure.Data;

namespace ArtAuction.API.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = "Admin")]
public class AdminController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AppDbContext _context;

    public AdminController(
        UserManager<ApplicationUser> userManager,
        AppDbContext context)
    {
        _userManager = userManager;
        _context = context;
    }

    /// <summary>
    /// Get list of pending artist approvals
    /// </summary>
    [HttpGet("artists/pending")]
    public async Task<IActionResult> GetPendingArtists()
    {
        var pendingArtists = await _userManager.Users
            .Where(u => u.Role == "Artist" && !u.IsApproved)
            .Select(u => new UserProfileDto
            {
                Id = u.Id,
                Username = u.UserName ?? string.Empty,
                Email = u.Email ?? string.Empty,
                Role = u.Role,
                ProfileImage = u.ProfileImage,
                IsApproved = u.IsApproved,
                CreatedAt = u.CreatedAt
            })
            .ToListAsync();

        return Ok(pendingArtists);
    }

    /// <summary>
    /// Approve an artist account
    /// </summary>
    [HttpPut("artists/{id}/approve")]
    public async Task<IActionResult> ApproveArtist(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null)
            return NotFound(new { message = "Artist not found" });

        if (user.Role != "Artist")
            return BadRequest(new { message = "User is not an artist" });

        user.IsApproved = true;
        var result = await _userManager.UpdateAsync(user);

        if (!result.Succeeded)
            return BadRequest(new { errors = result.Errors.Select(e => e.Description) });

        return Ok(new { message = "Artist approved successfully" });
    }

    /// <summary>
    /// Reject and delete an artist account
    /// </summary>
    [HttpPut("artists/{id}/reject")]
    public async Task<IActionResult> RejectArtist(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null)
            return NotFound(new { message = "Artist not found" });

        if (user.Role != "Artist")
            return BadRequest(new { message = "User is not an artist" });

        var result = await _userManager.DeleteAsync(user);

        if (!result.Succeeded)
            return BadRequest(new { errors = result.Errors.Select(e => e.Description) });

        return Ok(new { message = "Artist rejected and removed" });
    }

    /// <summary>
    /// Get list of artworks pending moderation
    /// </summary>
    [HttpGet("artworks/pending")]
    public async Task<IActionResult> GetPendingArtworks()
    {
        var pendingArtworks = await _context.Artworks
            .Where(a => a.Status == "Pending")
            .Include(a => a.Artist)
            .Include(a => a.Category)
            .Include(a => a.Images)
            .Include(a => a.ArtworkTags)
            .ThenInclude(at => at.Tag)
            .Select(a => new ArtworkDto
            {
                Id = a.Id,
                Title = a.Title,
                Description = a.Description,
                InitialPrice = a.InitialPrice,
                BuyNowPrice = a.BuyNowPrice,
                CurrentHighestBid = a.CurrentHighestBid,
                Status = a.Status,
                AuctionStartTime = a.AuctionStartTime,
                AuctionEndTime = a.AuctionEndTime,
                CreatedAt = a.CreatedAt,
                ArtistId = a.ArtistId,
                Artist = a.Artist == null ? null : new ArtistDto
                {
                    Id = a.Artist.Id,
                    Username = a.Artist.UserName ?? string.Empty,
                    ProfileImage = a.Artist.ProfileImage
                },
                Category = a.Category == null ? null : new CategoryDto { Id = a.Category.Id, Name = a.Category.Name },
                Images = a.Images.Select(ai => new ArtworkImageDto
                {
                    Id = ai.Id,
                    ImageUrl = ai.ImageUrl,
                    SortOrder = ai.SortOrder
                }).ToList(),
                Tags = a.ArtworkTags.Select(at => new TagDto { Id = at.Tag.Id, Name = at.Tag.Name }).ToList()
            })
            .ToListAsync();

        return Ok(pendingArtworks);
    }

    /// <summary>
    /// Approve an artwork
    /// </summary>
    [HttpPut("artworks/{id}/approve")]
    public async Task<IActionResult> ApproveArtwork(Guid id)
    {
        var artwork = await _context.Artworks.FindAsync(id);
        if (artwork == null)
            return NotFound(new { message = "Artwork not found" });

        artwork.Status = "Active";
        _context.Artworks.Update(artwork);
        await _context.SaveChangesAsync();

        return Ok(new { message = "Artwork approved successfully" });
    }

    /// <summary>
    /// Reject an artwork
    /// </summary>
    [HttpPut("artworks/{id}/reject")]
    public async Task<IActionResult> RejectArtwork(Guid id)
    {
        var artwork = await _context.Artworks.FindAsync(id);
        if (artwork == null)
            return NotFound(new { message = "Artwork not found" });

        artwork.Status = "Rejected";
        _context.Artworks.Update(artwork);
        await _context.SaveChangesAsync();

        return Ok(new { message = "Artwork rejected" });
    }
}
