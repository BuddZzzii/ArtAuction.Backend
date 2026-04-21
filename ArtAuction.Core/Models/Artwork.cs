namespace ArtAuction.Core.Models;

/// <summary>
/// Represents an artwork for auction
/// </summary>
public class Artwork
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string ArtistId { get; set; } = string.Empty;
    public virtual ApplicationUser? Artist { get; set; }

    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    public decimal InitialPrice { get; set; }
    public decimal? BuyNowPrice { get; set; }
    public decimal? CurrentHighestBid { get; set; }

    public string Status { get; set; } = "Pending"; // Pending, Active, Ended, Rejected
    
    public int? CategoryId { get; set; }
    public virtual Category? Category { get; set; }

    public DateTime AuctionStartTime { get; set; }
    public DateTime AuctionEndTime { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public ICollection<ArtworkImage> Images { get; set; } = new List<ArtworkImage>();
    public ICollection<ArtworkTag> ArtworkTags { get; set; } = new List<ArtworkTag>();
    public ICollection<Bid> Bids { get; set; } = new List<Bid>();
    public ICollection<WatchlistItem> WatchlistItems { get; set; } = new List<WatchlistItem>();
    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
    public virtual AuctionResult? AuctionResult { get; set; }
}
