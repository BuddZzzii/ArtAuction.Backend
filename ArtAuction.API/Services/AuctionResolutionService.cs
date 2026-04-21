using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using ArtAuction.Infrastructure.Data;
using ArtAuction.Core.Models;
using ArtAuction.API.Hubs;

namespace ArtAuction.API.Services;

/// <summary>
/// Background service that runs every 60 seconds to resolve ended auctions
/// Determines winners, creates AuctionResults, and sends notifications
/// </summary>
public class AuctionResolutionService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IHubContext<AuctionHub> _hubContext;
    private readonly ILogger<AuctionResolutionService> _logger;

    public AuctionResolutionService(
        IServiceProvider serviceProvider,
        IHubContext<AuctionHub> hubContext,
        ILogger<AuctionResolutionService> logger)
    {
        _serviceProvider = serviceProvider;
        _hubContext = hubContext;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("✅ AuctionResolutionService started - checking for ended auctions every 60 seconds");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ResolveEndedAuctions();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error resolving auctions");
            }

            // Wait 60 seconds before next check
            await Task.Delay(TimeSpan.FromSeconds(60), stoppingToken);
        }

        _logger.LogInformation("⛔ AuctionResolutionService stopped");
    }

    private async Task ResolveEndedAuctions()
    {
        using var scope = _serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var now = DateTime.UtcNow;

        // Find all active auctions that have ended
        var endedArtworks = await db.Artworks
            .Where(a => a.Status == "Active" && a.AuctionEndTime <= now)
            .Include(a => a.Artist)
            .Include(a => a.Bids)
            .ThenInclude(b => b.Bidder)
            .ToListAsync();

        if (endedArtworks.Count == 0)
            return;

        _logger.LogInformation($"🔍 Found {endedArtworks.Count} ended auction(s) to resolve");

        foreach (var artwork in endedArtworks)
        {
            try
            {
                // Find highest bid
                var highestBid = artwork.Bids
                    .OrderByDescending(b => b.Amount)
                    .FirstOrDefault();

                string? winnerId = null;
                decimal? finalPrice = null;
                string winnerName = "No Bidders";

                if (highestBid != null)
                {
                    winnerId = highestBid.BidderId;
                    finalPrice = highestBid.Amount;
                    winnerName = highestBid.Bidder?.UserName ?? "Unknown";

                    _logger.LogInformation($"🏆 Artwork '{artwork.Title}' won by {winnerName} for ${finalPrice}");

                    // Create winner notification
                    var winnerNotification = new Notification
                    {
                        Id = Guid.NewGuid(),
                        UserId = winnerId,
                        Message = $"🎉 Congratulations! You won '{artwork.Title}' for ${finalPrice}!",
                        Type = "WinnerAlert",
                        CreatedAt = DateTime.UtcNow,
                        ArtworkId = artwork.Id,
                        IsRead = false
                    };

                    db.Notifications.Add(winnerNotification);

                    // Send real-time notification to winner via SignalR
                    await _hubContext.Clients.User(winnerId)
                        .SendAsync("WinnerNotification", new
                        {
                            Message = winnerNotification.Message,
                            Type = "WinnerAlert",
                            ArtworkId = artwork.Id,
                            ArtworkTitle = artwork.Title,
                            FinalPrice = finalPrice,
                            CreatedAt = DateTime.UtcNow
                        });

                    // Notify all other bidders they were outbid (optional - enhances UX)
                    var otherBidders = artwork.Bids
                        .Where(b => b.BidderId != winnerId)
                        .Select(b => b.BidderId)
                        .Distinct();

                    foreach (var bidderId in otherBidders)
                    {
                        var outbidNotification = new Notification
                        {
                            Id = Guid.NewGuid(),
                            UserId = bidderId,
                            Message = $"Auction ended for '{artwork.Title}'. Better luck next time!",
                            Type = "AuctionEnd",
                            CreatedAt = DateTime.UtcNow,
                            ArtworkId = artwork.Id,
                            IsRead = false
                        };

                        db.Notifications.Add(outbidNotification);
                    }
                }
                else
                {
                    _logger.LogInformation($"⚠️ Artwork '{artwork.Title}' ended with no bids");
                }

                // Create auction result (winner info)
                var result = new AuctionResult
                {
                    Id = Guid.NewGuid(),
                    ArtworkId = artwork.Id,
                    WinnerId = winnerId,
                    FinalPrice = finalPrice,
                    ResolvedAt = now
                };

                db.AuctionResults.Add(result);

                // Update artwork status
                artwork.Status = "Ended";

                // Broadcast auction ended event to all viewers
                await _hubContext.Clients.Group(artwork.Id.ToString())
                    .SendAsync("AuctionEnded", new
                    {
                        ArtworkId = artwork.Id,
                        ArtworkTitle = artwork.Title,
                        WinnerName = winnerName,
                        FinalPrice = finalPrice,
                        ResolvedAt = now,
                        HasWinner = highestBid != null
                    });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"❌ Error resolving auction for artwork {artwork.Id}");
            }
        }

        // Save all changes
        await db.SaveChangesAsync();
        _logger.LogInformation($"✅ Successfully resolved {endedArtworks.Count} auction(s)");
    }
}
