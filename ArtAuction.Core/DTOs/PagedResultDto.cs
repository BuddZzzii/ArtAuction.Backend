namespace ArtAuction.Core.DTOs;

public class PagedResult<T>
{
    public List<T> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => (TotalCount + PageSize - 1) / PageSize;
    public bool HasPreviousPage => Page > 1;
    public bool HasNextPage => Page < TotalPages;
}

public class ArtworkListItemDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string ArtistName { get; set; } = string.Empty;
    public string? PrimaryImageUrl { get; set; }
    public string Status { get; set; } = string.Empty;
    public decimal InitialPrice { get; set; }
    public decimal? CurrentHighestBid { get; set; }
    public DateTime AuctionEndTime { get; set; }
    public int BidCount { get; set; }
}

public class CreateArtworkWithImageDto
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal InitialPrice { get; set; }
    public decimal? BuyNowPrice { get; set; }
    public int? CategoryId { get; set; }
    public DateTime AuctionStartTime { get; set; }
    public DateTime AuctionEndTime { get; set; }
    public List<int> TagIds { get; set; } = new();
    public List<string> ImageUrls { get; set; } = new(); // For newly uploaded image URLs
}
