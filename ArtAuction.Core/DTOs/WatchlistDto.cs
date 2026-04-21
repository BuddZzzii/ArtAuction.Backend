namespace ArtAuction.Core.DTOs;

public class WatchlistItemDto
{
    public Guid Id { get; set; }
    public Guid ArtworkId { get; set; }
    public string ArtworkTitle { get; set; } = string.Empty;
    public string ArtistName { get; set; } = string.Empty;
    public string? PrimaryImageUrl { get; set; }
    public decimal InitialPrice { get; set; }
    public decimal? CurrentHighestBid { get; set; }
    public DateTime AuctionEndTime { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime AddedAt { get; set; }
    public ArtworkDto? Artwork { get; set; }
}

public class AddToWatchlistRequest
{
    public Guid ArtworkId { get; set; }
}
