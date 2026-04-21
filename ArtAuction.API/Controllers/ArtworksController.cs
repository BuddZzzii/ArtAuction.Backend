using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ArtAuction.Core.DTOs;
using ArtAuction.Core.Models;
using ArtAuction.Core.Interfaces;
using ArtAuction.Infrastructure.Data;
using ArtAuction.API.Services;

namespace ArtAuction.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ArtworksController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IArtworkRepository _artworkRepository;
    private readonly IImageService _imageService;
    private readonly ILogger<ArtworksController> _logger;

    public ArtworksController(
        AppDbContext context,
        UserManager<ApplicationUser> userManager,
        IArtworkRepository artworkRepository,
        IImageService imageService,
        ILogger<ArtworksController> logger)
    {
        _context = context;
        _userManager = userManager;
        _artworkRepository = artworkRepository;
        _imageService = imageService;
        _logger = logger;
    }

    // ✅ IMAGE PIPELINE: Helper that turns a relative path like "/uploads/abc.jpg"
    // into an absolute URL like "https://localhost:5000/uploads/abc.jpg".
    // This is what the React frontend needs to render images across origins.
    private string BuildAbsoluteImageUrl(string relativeOrAbsolute)
    {
        if (string.IsNullOrWhiteSpace(relativeOrAbsolute))
            return relativeOrAbsolute;

        // If ImageService already returned a full URL (e.g. Cloudinary), pass it through.
        if (relativeOrAbsolute.StartsWith("http://") || relativeOrAbsolute.StartsWith("https://"))
            return relativeOrAbsolute;

        // Build: scheme + host + relative path  →  https://localhost:5000/uploads/abc.jpg
        return $"{Request.Scheme}://{Request.Host}{relativeOrAbsolute}";
    }

    /// <summary>
    /// Browse active artworks (filterable + paginated)
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<ArtworkListItemDto>), 200)]
    public async Task<IActionResult> GetArtworks(
        [FromQuery] int? categoryId = null,
        [FromQuery] string? searchTerm = null,
        [FromQuery] string? tags = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 12)
    {
        try
        {
            var filter = new ArtworkFilter
            {
                CategoryId = categoryId,
                SearchTerm = searchTerm,
                TagIds = string.IsNullOrEmpty(tags) 
                    ? null 
                    : tags.Split(',').Select(int.Parse).ToList()
            };

            var result = await _artworkRepository.GetAllActiveAsync(filter, pageNumber, pageSize);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting artworks");
            return StatusCode(500, new { message = "Error retrieving artworks" });
        }
    }

    /// <summary>
    /// Get single artwork detail with tags and bids
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(ArtworkDto), 200)]
    public async Task<IActionResult> GetArtwork(Guid id)
    {
        var artwork = await _artworkRepository.GetByIdWithDetailsAsync(id);
        if (artwork == null)
            return NotFound(new { message = "Artwork not found" });

        return Ok(artwork);
    }

    /// <summary>
    /// Create new artwork (Admin or Approved Artist)
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "Admin, Artist")] // ⚡ GOD MODE: Admins allowed
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> CreateArtwork(
        [FromForm] CreateArtworkWithImageDto request,
        [FromForm] List<IFormFile>? images)
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var user = await _userManager.FindByIdAsync(userId);

        // ⚡ GOD MODE: Bypass Artist approval check if user is an Admin
        if (user?.Role != "Admin")
        {
            if (user?.Role != "Artist" || !user.IsApproved)
                return Forbid("Only approved artists can create artworks");
        }

        try
        {
            // ✅ IMAGE PIPELINE: Upload files → get back relative paths (/uploads/xxx.jpg)
            // → convert each to an absolute URL so the DB stores a fully usable link.
            var imageUrls = new List<string>();

            if (images != null && images.Count > 0)
            {
                var relativePaths = await _imageService.UploadMultipleImagesAsync(images);
                imageUrls = relativePaths.Select(BuildAbsoluteImageUrl).ToList();
            }
            else if (request.ImageUrls != null && request.ImageUrls.Count > 0)
            {
                // Caller supplied URLs directly (e.g. from a CDN); normalise them too.
                imageUrls = request.ImageUrls.Select(BuildAbsoluteImageUrl).ToList();
            }

            if (imageUrls.Count == 0)
                return BadRequest(new { message = "At least one image is required" });

            var artwork = new Artwork
            {
                ArtistId = userId,
                Title = request.Title,
                Description = request.Description,
                InitialPrice = request.InitialPrice,
                BuyNowPrice = request.BuyNowPrice,
                CategoryId = request.CategoryId,
                AuctionStartTime = request.AuctionStartTime,
                AuctionEndTime = request.AuctionEndTime,

                // ⚡ THE FIX: Admins go straight to live "Active" status. Artists get "Pending".
                Status = (user?.Role == "Admin") ? "Active" : "Pending",

                CreatedAt = DateTime.UtcNow
            };

            _context.Artworks.Add(artwork);

            // Add tags
            if (request.TagIds != null && request.TagIds.Any())
            {
                var tagEntities = await _context.Tags
                    .Where(t => request.TagIds.Contains(t.Id))
                    .ToListAsync();

                foreach (var tag in tagEntities)
                {
                    _context.ArtworkTags.Add(new ArtworkTag { ArtworkId = artwork.Id, TagId = tag.Id });
                }
            }

            // Add images — absolute URLs are already resolved above
            int sortOrder = 0;
            foreach (var imageUrl in imageUrls)
            {
                _context.ArtworkImages.Add(new ArtworkImage
                {
                    ArtworkId = artwork.Id,
                    ImageUrl = imageUrl,   // ✅ e.g. "https://localhost:5000/uploads/abc.jpg"
                    SortOrder = sortOrder++
                });
            }

            await _context.SaveChangesAsync();

            _logger.LogInformation("Artwork created: {ArtworkId} by user {UserId}", artwork.Id, userId);
            return CreatedAtAction(
                nameof(GetArtwork),
                new { id = artwork.Id },
                new { message = "Artwork created successfully", artworkId = artwork.Id });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating artwork");
            return StatusCode(500, new { message = "Error creating artwork" });
        }
    }

    /// <summary>
    /// Update artwork (Admin or Artist owner)
    /// </summary>
    [HttpPut("{id}")]
    [Authorize(Roles = "Admin, Artist")] // ⚡ GOD MODE: Admins allowed
    public async Task<IActionResult> UpdateArtwork(Guid id, [FromBody] UpdateArtworkRequest request)
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var user = await _userManager.FindByIdAsync(userId);
        var artwork = await _artworkRepository.GetByIdAsync(id);
        if (artwork == null)
            return NotFound();

        // ⚡ GOD MODE: Let Admins edit ANY artwork, Artists can only edit their own
        if (user?.Role != "Admin" && artwork.ArtistId != userId)
            return Forbid("You can only update your own artworks");

        if (artwork.Status != "Pending" && user?.Role != "Admin")
            return BadRequest(new { message = "Can only update pending artworks" });

        if (!string.IsNullOrEmpty(request.Title))
            artwork.Title = request.Title;

        if (!string.IsNullOrEmpty(request.Description))
            artwork.Description = request.Description;

        if (request.CategoryId.HasValue)
            artwork.CategoryId = request.CategoryId;

        if (request.TagIds != null && request.TagIds.Any())
        {
            _context.ArtworkTags.RemoveRange(artwork.ArtworkTags);

            var tags = await _context.Tags
                .Where(t => request.TagIds.Contains(t.Id))
                .ToListAsync();

            foreach (var tag in tags)
            {
                _context.ArtworkTags.Add(new ArtworkTag { ArtworkId = artwork.Id, TagId = tag.Id });
            }
        }

        await _artworkRepository.UpdateAsync(artwork);
        _logger.LogInformation("Artwork updated: {ArtworkId}", id);
        return Ok(new { message = "Artwork updated successfully" });
    }

    /// <summary>
    /// Delete artwork (Admin or Artist owner)
    /// </summary>
    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin, Artist")] // ⚡ GOD MODE: Admins allowed
    public async Task<IActionResult> DeleteArtwork(Guid id)
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var user = await _userManager.FindByIdAsync(userId);
        var artwork = await _artworkRepository.GetByIdAsync(id);
        if (artwork == null)
            return NotFound();

        // ⚡ GOD MODE: Let Admins delete ANY artwork
        if (user?.Role != "Admin" && artwork.ArtistId != userId)
            return Forbid("You can only delete your own artworks");

        // Delete images from disk via ImageService
        foreach (var image in artwork.Images)
        {
            await _imageService.DeleteImageAsync(image.ImageUrl);
        }

        await _artworkRepository.DeleteAsync(id);
        _logger.LogInformation("Artwork deleted: {ArtworkId}", id);
        return NoContent();
    }

    /// <summary>
    /// Get all own artworks (any status) - Admin or Artist
    /// </summary>
    [HttpGet("my")]
    [Authorize(Roles = "Admin, Artist")]
    public async Task<IActionResult> GetMyArtworks()
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var artworks = await _artworkRepository.GetByArtistIdAsync(userId);
        return Ok(artworks);
    }

    /// <summary>
    /// Extend auction end time (Admin or Artist owner)
    /// </summary>
    [HttpPut("{id}/extend")]
    [Authorize(Roles = "Admin, Artist")] // ⚡ GOD MODE: Admins allowed
    public async Task<IActionResult> ExtendAuction(Guid id, [FromBody] ExtendAuctionRequest request)
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var user = await _userManager.FindByIdAsync(userId);
        var artwork = await _artworkRepository.GetByIdAsync(id);
        if (artwork == null)
            return NotFound(new { message = "Artwork not found" });

        // ⚡ GOD MODE: Let Admins extend ANY artwork
        if (user?.Role != "Admin" && artwork.ArtistId != userId)
            return Forbid("You can only extend your own artworks");

        if (artwork.Status != "Active" && user?.Role != "Admin")
            return BadRequest(new { message = "Can only extend active auctions" });

        if (request.ExtensionMinutes <= 0 || request.ExtensionMinutes > 10080) // Max 7 days
            return BadRequest(new { message = "Extension must be between 1 and 10080 minutes (7 days)" });

        artwork.AuctionEndTime = artwork.AuctionEndTime.AddMinutes(request.ExtensionMinutes);
        await _artworkRepository.UpdateAsync(artwork);

        _logger.LogInformation(
            "Auction extended for artwork: {ArtworkId}, new end time: {EndTime}",
            id, artwork.AuctionEndTime);

        return Ok(new { message = "Auction extended successfully", newEndTime = artwork.AuctionEndTime });
    }
}

public class ExtendAuctionRequest
{
    public int ExtensionMinutes { get; set; }
}