using Microsoft.AspNetCore.Identity;

namespace ArtAuction.Core.Models;

/// <summary>
/// Extended Identity User model for the Art Auction application
/// </summary>
public class ApplicationUser : IdentityUser
{
    /// <summary>
    /// User role: Admin, Artist, or Buyer
    /// </summary>
    public string Role { get; set; } = "Buyer";

    /// <summary>
    /// Whether the artist account is approved by admin
    /// </summary>
    public bool IsApproved { get; set; } = false;

    /// <summary>
    /// URL to user's profile image
    /// </summary>
    public string? ProfileImage { get; set; }

    /// <summary>
    /// Account creation timestamp
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public ICollection<Artwork> ArtworksAsArtist { get; set; } = new List<Artwork>();
    public ICollection<Bid> Bids { get; set; } = new List<Bid>();
    public ICollection<WatchlistItem> WatchlistItems { get; set; } = new List<WatchlistItem>();
    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
    public ICollection<AuctionResult> AuctionResultsAsWinner { get; set; } = new List<AuctionResult>();
}
