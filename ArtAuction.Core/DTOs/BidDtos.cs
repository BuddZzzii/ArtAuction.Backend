namespace ArtAuction.Core.DTOs;

public class BidDto
{
    public Guid Id { get; set; }
    public string BidderId { get; set; } = string.Empty;
    public string? BidderName { get; set; }
    public decimal Amount { get; set; }
    public DateTime PlacedAt { get; set; }
}

public class PlaceBidRequest
{
    public Guid ArtworkId { get; set; }
    public decimal Amount { get; set; }
}

public class NotificationDto
{
    public Guid Id { get; set; }
    public string Message { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }
    public Guid? ArtworkId { get; set; }
}
