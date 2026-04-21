using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ArtAuction.Core.Models;

namespace ArtAuction.Infrastructure.Data;

public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Artwork> Artworks { get; set; }
    public DbSet<Category> Categories { get; set; }
    public DbSet<Tag> Tags { get; set; }
    public DbSet<ArtworkTag> ArtworkTags { get; set; }
    public DbSet<ArtworkImage> ArtworkImages { get; set; }
    public DbSet<Bid> Bids { get; set; }
    public DbSet<WatchlistItem> WatchlistItems { get; set; }
    public DbSet<Notification> Notifications { get; set; }
    public DbSet<AuctionResult> AuctionResults { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Configure ApplicationUser
        builder.Entity<ApplicationUser>()
            .HasMany(u => u.ArtworksAsArtist)
            .WithOne(a => a.Artist)
            .HasForeignKey(a => a.ArtistId)
            .OnDelete(DeleteBehavior.Cascade);

        // NoAction: SQL Server disallows multiple CASCADE paths (User→Bids vs User→Artworks→Bids).
        builder.Entity<ApplicationUser>()
            .HasMany(u => u.Bids)
            .WithOne(b => b.Bidder)
            .HasForeignKey(b => b.BidderId)
            .OnDelete(DeleteBehavior.NoAction);

        // NoAction: same multiple-CASCADE issue as Bids (User→Watchlist vs User→Artworks→Watchlist).
        builder.Entity<ApplicationUser>()
            .HasMany(u => u.WatchlistItems)
            .WithOne(w => w.Buyer)
            .HasForeignKey(w => w.BuyerId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.Entity<ApplicationUser>()
            .HasMany(u => u.Notifications)
            .WithOne(n => n.User)
            .HasForeignKey(n => n.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // Configure Artwork
        builder.Entity<Artwork>()
            .HasMany(a => a.Bids)
            .WithOne(b => b.Artwork)
            .HasForeignKey(b => b.ArtworkId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Artwork>()
            .HasMany(a => a.ArtworkTags)
            .WithOne(at => at.Artwork)
            .HasForeignKey(at => at.ArtworkId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Artwork>()
            .HasMany(a => a.Images)
            .WithOne(ai => ai.Artwork)
            .HasForeignKey(ai => ai.ArtworkId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Artwork>()
            .HasMany(a => a.WatchlistItems)
            .WithOne(w => w.Artwork)
            .HasForeignKey(w => w.ArtworkId)
            .OnDelete(DeleteBehavior.Cascade);

        // Configure ArtworkTag (composite key)
        builder.Entity<ArtworkTag>()
            .HasKey(at => new { at.ArtworkId, at.TagId });

        // Seed default data
        SeedData(builder);
    }

    private void SeedData(ModelBuilder builder)
    {
        // Seed categories
        var categories = new[]
        {
            new Category { Id = 1, Name = "Painting" },
            new Category { Id = 2, Name = "Sculpture" },
            new Category { Id = 3, Name = "Photography" },
            new Category { Id = 4, Name = "Digital Art" },
            new Category { Id = 5, Name = "Jewelry" }
        };

        builder.Entity<Category>().HasData(categories);

        // Seed tags
        var tags = new[]
        {
            new Tag { Id = 1, Name = "Abstract" },
            new Tag { Id = 2, Name = "Modern" },
            new Tag { Id = 3, Name = "Contemporary" },
            new Tag { Id = 4, Name = "Vintage" },
            new Tag { Id = 5, Name = "Classic" },
            new Tag { Id = 6, Name = "Impressionist" },
            new Tag { Id = 7, Name = "Surreal" },
            new Tag { Id = 8, Name = "Minimalist" }
        };

        builder.Entity<Tag>().HasData(tags);

        // Seed default admin user (password: Admin@123)
        var hasher = new PasswordHasher<ApplicationUser>();
        var adminUser = new ApplicationUser
        {
            Id = "00000000-0000-0000-0000-000000000001",
            UserName = "admin",
            NormalizedUserName = "ADMIN",
            Email = "admin@artauction.com",
            NormalizedEmail = "ADMIN@ARTAUCTION.COM",
            EmailConfirmed = true,
            Role = "Admin",
            IsApproved = true,
            CreatedAt = DateTime.UtcNow,
            SecurityStamp = string.Empty,
            ConcurrencyStamp = string.Empty
        };
        adminUser.PasswordHash = hasher.HashPassword(adminUser, "Admin@123");

        builder.Entity<ApplicationUser>().HasData(adminUser);
    }
}
