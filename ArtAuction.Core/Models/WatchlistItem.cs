namespace ArtAuction.Core.Models;

public class WatchlistItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    
    public string BuyerId { get; set; } = string.Empty;
    public virtual ApplicationUser? Buyer { get; set; }
    
    public Guid ArtworkId { get; set; }
    public virtual Artwork Artwork { get; set; } = null!;
    
    public DateTime AddedAt { get; set; } = DateTime.UtcNow;
}
