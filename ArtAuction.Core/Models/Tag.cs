namespace ArtAuction.Core.Models;

public class Tag
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;

    public ICollection<ArtworkTag> ArtworkTags { get; set; } = new List<ArtworkTag>();
}
