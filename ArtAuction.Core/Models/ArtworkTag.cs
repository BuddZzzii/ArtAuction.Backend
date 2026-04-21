namespace ArtAuction.Core.Models;

public class ArtworkTag
{
    public Guid ArtworkId { get; set; }
    public virtual Artwork Artwork { get; set; } = null!;

    public int TagId { get; set; }
    public virtual Tag Tag { get; set; } = null!;
}
