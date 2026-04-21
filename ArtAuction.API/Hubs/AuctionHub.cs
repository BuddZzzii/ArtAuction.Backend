using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.Authorization;

namespace ArtAuction.API.Hubs;

[Authorize]
public class AuctionHub : Hub
{
    private readonly ILogger<AuctionHub> _logger;

    public AuctionHub(ILogger<AuctionHub> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// User joins an auction room for real-time updates
    /// </summary>
    public async Task JoinAuctionRoom(string artworkId)
    {
        try
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, artworkId);
            _logger.LogInformation($"User {Context.User?.Identity?.Name} joined artwork room {artworkId}");
            
            // Notify room that someone joined
            await Clients.Group(artworkId).SendAsync("UserJoinedRoom", new
            {
                Message = "A new viewer joined",
                ArtworkId = artworkId
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error joining artwork room {artworkId}");
        }
    }

    /// <summary>
    /// User leaves an auction room
    /// </summary>
    public async Task LeaveAuctionRoom(string artworkId)
    {
        try
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, artworkId);
            _logger.LogInformation($"User {Context.User?.Identity?.Name} left artwork room {artworkId}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error leaving artwork room {artworkId}");
        }
    }

    /// <summary>
    /// Called when client disconnects
    /// </summary>
    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        if (exception != null)
            _logger.LogError(exception, $"SignalR disconnection error for user {Context.User?.Identity?.Name}");
        
        await base.OnDisconnectedAsync(exception);
    }
}
