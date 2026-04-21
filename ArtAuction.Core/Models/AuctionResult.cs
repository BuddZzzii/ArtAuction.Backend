namespace ArtAuction.Core.Models;

public class AuctionResult
{
    public Guid Id { get; set; } = Guid.NewGuid();
    
    public Guid ArtworkId { get; set; }
    public virtual Artwork Artwork { get; set; } = null!;
    
    public string? WinnerId { get; set; }
    public virtual ApplicationUser? Winner { get; set; }
    
    public decimal? FinalPrice { get; set; }
    public DateTime ResolvedAt { get; set; } = DateTime.UtcNow;
}
