namespace ArtAuction.Core.Models;

public class Bid
{
    public Guid Id { get; set; } = Guid.NewGuid();
    
    public Guid ArtworkId { get; set; }
    public virtual Artwork Artwork { get; set; } = null!;
    
    public string BidderId { get; set; } = string.Empty;
    public virtual ApplicationUser? Bidder { get; set; }
    
    public decimal Amount { get; set; }
    public DateTime PlacedAt { get; set; } = DateTime.UtcNow;
}
