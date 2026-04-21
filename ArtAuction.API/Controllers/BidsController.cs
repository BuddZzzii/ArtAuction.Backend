using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ArtAuction.Core.DTOs;
using ArtAuction.Core.Models;
using ArtAuction.Infrastructure.Data;

namespace ArtAuction.API.Controllers;

[ApiController]
[Route("api")]
public class BidsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    // ✅ BID RULE: Minimum increment enforced in ONE place on the backend.
    // The frontend reads this value from the API response — it never guesses.
    private const decimal MinimumBidIncrement = 10m;

    public BidsController(AppDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    /// <summary>
    /// Get bid history for an artwork (name + amount + time)
    /// </summary>
    [HttpGet("artworks/{artworkId}/bids")]
    public async Task<IActionResult> GetArtworkBids(Guid artworkId)
    {
        var artwork = await _context.Artworks.FindAsync(artworkId);
        if (artwork == null)
            return NotFound(new { message = "Artwork not found" });

        var bids = await _context.Bids
            .Where(b => b.ArtworkId == artworkId)
            .Include(b => b.Bidder)
            .OrderByDescending(b => b.PlacedAt)
            .Select(b => new BidDto
            {
                Id = b.Id,
                BidderId = b.BidderId,
                BidderName = b.Bidder != null ? b.Bidder.UserName : "Anonymous",
                Amount = b.Amount,
                PlacedAt = b.PlacedAt
            })
            .ToListAsync();

        return Ok(bids);
    }

    /// <summary>
    /// Place a bid on an artwork ($10 min increment enforced server-side).
    /// Returns the new currentBid and the next minimumBid so the frontend
    /// never has to guess — it just reads what the server says.
    /// </summary>
    [HttpPost("bids")]
    [Authorize(Roles = "Buyer")]
    public async Task<IActionResult> PlaceBid([FromBody] PlaceBidRequest request)
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        // Load artwork WITH its existing bids so the outbid query below is correct
        var artwork = await _context.Artworks
            .Include(a => a.Bids)
            .FirstOrDefaultAsync(a => a.Id == request.ArtworkId);

        if (artwork == null)
            return NotFound(new { message = "Artwork not found" });

        // ✅ FIX BUG 2: The minimum bid is calculated in exactly one place.
        // InitialPrice is the floor when no bids exist yet.
        // Once a bid exists, the floor is currentHighestBid + $10.
        decimal minimumBid = artwork.CurrentHighestBid.HasValue
            ? artwork.CurrentHighestBid.Value + MinimumBidIncrement
            : artwork.InitialPrice;

        if (request.Amount < minimumBid)
            return BadRequest(new
            {
                message = $"Your bid must be at least ${minimumBid:F2}. " +
                           $"The minimum increment is ${MinimumBidIncrement:F0}."
            });

        if (artwork.AuctionEndTime < DateTime.UtcNow)
            return BadRequest(new { message = "This auction has already ended." });

        if (artwork.Status != "Active")
            return BadRequest(new { message = "This artwork is not currently accepting bids." });

        // Record the bid
        var bid = new Bid
        {
            ArtworkId  = request.ArtworkId,
            BidderId   = userId,
            Amount     = request.Amount,
            PlacedAt   = DateTime.UtcNow
        };

        // ✅ FIX BUG 1: Persist the new highest bid back to the Artworks table.
        // This is the write that makes BrowsePage show the correct price after navigation.
        artwork.CurrentHighestBid = request.Amount;

        _context.Bids.Add(bid);
        _context.Artworks.Update(artwork);

        // Notify anyone who has been outbid
        var outbidUserIds = artwork.Bids
            .Where(b => b.Amount < request.Amount && b.BidderId != userId)
            .Select(b => b.BidderId)
            .Distinct();

        foreach (var outbidUserId in outbidUserIds)
        {
            _context.Notifications.Add(new Notification
            {
                UserId    = outbidUserId,
                ArtworkId = artwork.Id,
                Message   = $"You have been outbid on '{artwork.Title}'",
                Type      = "OutBid",
                CreatedAt = DateTime.UtcNow
            });
        }

        await _context.SaveChangesAsync();

        // ✅ FIX BUG 2 (Frontend side): Return the new ground-truth price AND the
        // next minimum so the React form can set its <input min={}> exactly right.
        // The frontend NEVER calculates the minimum itself — it reads it from here.
        decimal nextMinimumBid = request.Amount + MinimumBidIncrement;

        return Ok(new
        {
            message        = "Bid placed successfully",
            currentBid     = request.Amount,
            minimumNextBid = nextMinimumBid
        });
    }
}