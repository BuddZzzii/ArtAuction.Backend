using ArtAuction.Core.Models;
using ArtAuction.Core.DTOs;

namespace ArtAuction.Core.Interfaces;

public class ArtworkFilter
{
    public string? SearchTerm { get; set; }
    public int? CategoryId { get; set; }
    public List<int>? TagIds { get; set; }
    public string? ArtistId { get; set; }
    public string? Status { get; set; }
}

public interface IArtworkRepository
{
    Task<PagedResult<ArtworkListItemDto>> GetAllActiveAsync(ArtworkFilter filters, int page = 1, int pageSize = 12);
    Task<List<ArtworkDto>> GetByArtistIdAsync(string artistId);
    Task<ArtworkDto?> GetByIdWithDetailsAsync(Guid id);
    Task<Artwork?> GetByIdAsync(Guid id);
    Task CreateAsync(Artwork artwork);
    Task UpdateAsync(Artwork artwork);
    Task DeleteAsync(Guid id);
    Task SaveChangesAsync();
}
