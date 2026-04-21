namespace ArtAuction.Core.DTOs;

public class ArtworkDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal InitialPrice { get; set; }
    public decimal? BuyNowPrice { get; set; }
    public decimal? CurrentHighestBid { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime AuctionStartTime { get; set; }
    public DateTime AuctionEndTime { get; set; }
    public DateTime CreatedAt { get; set; }
    public string ArtistId { get; set; } = string.Empty;
    public ArtistDto? Artist { get; set; }
    public CategoryDto? Category { get; set; }
    public List<ArtworkImageDto> Images { get; set; } = new();
    public List<TagDto> Tags { get; set; } = new();
}

public class CreateArtworkRequest
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal InitialPrice { get; set; }
    public decimal? BuyNowPrice { get; set; }
    public int? CategoryId { get; set; }
    public DateTime AuctionStartTime { get; set; }
    public DateTime AuctionEndTime { get; set; }
    public List<int> TagIds { get; set; } = new();
    public List<string> ImageUrls { get; set; } = new();
}

public class UpdateArtworkRequest
{
    public string? Title { get; set; }
    public string? Description { get; set; }
    public int? CategoryId { get; set; }
    public List<int>? TagIds { get; set; }
}

public class ArtworkImageDto
{
    public Guid Id { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public int SortOrder { get; set; }
}

public class CategoryDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public class TagDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public class ArtistDto
{
    public string Id { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string? ProfileImage { get; set; }
}
