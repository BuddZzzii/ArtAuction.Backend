namespace ArtAuction.Core.Models;

public class ArtworkImage
{
    public Guid Id { get; set; } = Guid.NewGuid();
    
    public Guid ArtworkId { get; set; }
    public virtual Artwork Artwork { get; set; } = null!;
    
    public string ImageUrl { get; set; } = string.Empty;
    public int SortOrder { get; set; } = 0;
}
