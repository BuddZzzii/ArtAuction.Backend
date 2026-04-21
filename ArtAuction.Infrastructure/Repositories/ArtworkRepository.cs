using Microsoft.EntityFrameworkCore;
using ArtAuction.Core.Interfaces;
using ArtAuction.Core.Models;
using ArtAuction.Core.DTOs;
using ArtAuction.Infrastructure.Data;

namespace ArtAuction.Infrastructure.Repositories;

public class ArtworkRepository : IArtworkRepository
{
    private readonly AppDbContext _context;

    public ArtworkRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<PagedResult<ArtworkListItemDto>> GetAllActiveAsync(ArtworkFilter filters, int page = 1, int pageSize = 12)
    {
        var query = _context.Artworks
            .Where(a => a.Status == "Active" && a.AuctionEndTime > DateTime.UtcNow)
            .Include(a => a.Artist)
            .Include(a => a.Category)
            .Include(a => a.Images)
            .Include(a => a.Bids)
            .AsQueryable();

        // Apply filters
        if (!string.IsNullOrEmpty(filters.SearchTerm))
        {
            var searchLower = filters.SearchTerm.ToLower();
            query = query.Where(a => 
                a.Title.ToLower().Contains(searchLower) || 
                a.Description.ToLower().Contains(searchLower));
        }

        if (filters.CategoryId.HasValue)
            query = query.Where(a => a.CategoryId == filters.CategoryId);

        if (filters.TagIds != null && filters.TagIds.Count > 0)
        {
            query = query.Where(a => 
                a.ArtworkTags.Any(at => filters.TagIds.Contains(at.TagId)));
        }

        if (!string.IsNullOrEmpty(filters.ArtistId))
            query = query.Where(a => a.ArtistId == filters.ArtistId);

        // Get total count before pagination
        var totalCount = await query.CountAsync();

        // Apply pagination and select
        var items = await query
            .OrderByDescending(a => a.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new ArtworkListItemDto
            {
                Id = a.Id,
                Title = a.Title,
                ArtistName = a.Artist != null ? a.Artist.UserName ?? "Unknown" : "Unknown",
                PrimaryImageUrl = a.Images.OrderBy(i => i.SortOrder).Select(i => i.ImageUrl).FirstOrDefault(),
                Status = a.Status,
                InitialPrice = a.InitialPrice,
                CurrentHighestBid = a.CurrentHighestBid,
                AuctionEndTime = a.AuctionEndTime,
                BidCount = a.Bids.Count
            })
            .ToListAsync();

        return new PagedResult<ArtworkListItemDto>
        {
            Items = items,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<List<ArtworkDto>> GetByArtistIdAsync(string artistId)
    {
        var artworks = await _context.Artworks
            .Where(a => a.ArtistId == artistId)
            .Include(a => a.Artist)
            .Include(a => a.Category)
            .Include(a => a.Images)
            .Include(a => a.ArtworkTags)
            .ThenInclude(at => at.Tag)
            .OrderByDescending(a => a.CreatedAt)
            .Select(a => MapToArtworkDto(a))
            .ToListAsync();

        return artworks;
    }

    public async Task<ArtworkDto?> GetByIdWithDetailsAsync(Guid id)
    {
        var artwork = await _context.Artworks
            .Include(a => a.Artist)
            .Include(a => a.Category)
            .Include(a => a.Images)
            .Include(a => a.ArtworkTags)
            .ThenInclude(at => at.Tag)
            .Include(a => a.Bids)
            .FirstOrDefaultAsync(a => a.Id == id);

        return artwork != null ? MapToArtworkDto(artwork) : null;
    }

    public async Task<Artwork?> GetByIdAsync(Guid id)
    {
        return await _context.Artworks
            .Include(a => a.ArtworkTags)
            .Include(a => a.Images)
            .FirstOrDefaultAsync(a => a.Id == id);
    }

    public async Task CreateAsync(Artwork artwork)
    {
        _context.Artworks.Add(artwork);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Artwork artwork)
    {
        _context.Artworks.Update(artwork);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        var artwork = await _context.Artworks.FindAsync(id);
        if (artwork != null)
        {
            _context.Artworks.Remove(artwork);
            await _context.SaveChangesAsync();
        }
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }

    private ArtworkDto MapToArtworkDto(Artwork artwork)
    {
        return new ArtworkDto
        {
            Id = artwork.Id,
            Title = artwork.Title,
            Description = artwork.Description,
            InitialPrice = artwork.InitialPrice,
            BuyNowPrice = artwork.BuyNowPrice,
            CurrentHighestBid = artwork.CurrentHighestBid,
            Status = artwork.Status,
            AuctionStartTime = artwork.AuctionStartTime,
            AuctionEndTime = artwork.AuctionEndTime,
            CreatedAt = artwork.CreatedAt,
            ArtistId = artwork.ArtistId,
            Artist = artwork.Artist == null ? null : new ArtistDto
            {
                Id = artwork.Artist.Id,
                Username = artwork.Artist.UserName ?? string.Empty,
                ProfileImage = artwork.Artist.ProfileImage
            },
            Category = artwork.Category == null ? null : new CategoryDto
            {
                Id = artwork.Category.Id,
                Name = artwork.Category.Name
            },
            Images = artwork.Images.OrderBy(i => i.SortOrder).Select(i => new ArtworkImageDto
            {
                Id = i.Id,
                ImageUrl = i.ImageUrl,
                SortOrder = i.SortOrder
            }).ToList(),
            Tags = artwork.ArtworkTags.Select(at => new TagDto
            {
                Id = at.Tag.Id,
                Name = at.Tag.Name
            }).ToList()
        };
    }
}
