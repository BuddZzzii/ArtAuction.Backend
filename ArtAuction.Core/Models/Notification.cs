namespace ArtAuction.Core.Models;

public class Notification
{
    public Guid Id { get; set; } = Guid.NewGuid();
    
    public string UserId { get; set; } = string.Empty;
    public virtual ApplicationUser? User { get; set; }
    
    public string Message { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty; // WinnerAlert, OutBid, AuctionEnd
    
    public bool IsRead { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    public Guid? ArtworkId { get; set; }
    public virtual Artwork? Artwork { get; set; }
}
