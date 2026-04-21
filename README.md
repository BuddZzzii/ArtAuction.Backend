# Art Auction Backend API

A .NET 8 WebAPI for the Art Auction Application with JWT authentication, Entity Framework Core, and comprehensive REST endpoints.

## Project Structure

```
ArtAuction.Backend/
├── ArtAuction.API/                 # Main API project
│   ├── Controllers/                # API controllers
│   ├── Services/                   # Business logic services
│   ├── Program.cs                  # Application configuration
│   └── appsettings.json           # Configuration
├── ArtAuction.Core/                # Core models and DTOs
│   ├── Models/                     # Domain models
│   └── DTOs/                       # Data transfer objects
└── ArtAuction.Infrastructure/      # Data access layer
    └── Data/
        └── AppDbContext.cs         # Entity Framework context
```

## Prerequisites

- .NET 8 SDK
- SQL Server (LocalDB or Express)
- Visual Studio 2022 or VS Code with C# Dev Kit

## Getting Started

### 1. Configure Database Connection

Edit `ArtAuction.API/appsettings.json`:

```json
{
    "ConnectionStrings": {
        "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=ArtAuctionDb;Trusted_Connection=true;"
    }
}
```

### 2. Update JWT Secret

Replace the JWT key in `appsettings.json` with a secure 256-bit key:

```json
{
    "Jwt": {
        "Key": "your-very-long-secret-key-that-is-at-least-32-characters-long-for-HS256",
        "Issuer": "ArtAuctionAPI",
        "Audience": "ArtAuctionClients",
        "ExpireMinutes": 60
    }
}
```

### 3. Create Database

```bash
cd ArtAuction.API
dotnet ef database update
```

This will:

- Create the database
- Run all migrations
- Seed default data (Admin user, Categories, Tags)

### 4. Run the API

```bash
cd ArtAuction.API
dotnet run
```

The API will be available at `https://localhost:5001` with Swagger UI at `/swagger`.

## API Endpoints

### Authentication

- `POST /api/auth/register` - Register new user
- `POST /api/auth/login` - Login and get JWT token

### Users

- `GET /api/users/me` - Get current user profile
- `PUT /api/users/me` - Update user profile

### Artworks

- `GET /api/artworks` - Browse active artworks (paginated)
- `GET /api/artworks/{id}` - Get artwork details
- `POST /api/artworks` - Create new artwork (Artist only)
- `PUT /api/artworks/{id}` - Update artwork (Artist owner only)
- `DELETE /api/artworks/{id}` - Delete artwork (Artist owner only)
- `GET /api/artworks/my` - Get own artworks (Artist only)

### Categories & Tags

- `GET /api/categories` - Get all categories
- `GET /api/tags` - Get all tags

### Bidding

- `GET /api/artworks/{id}/bids` - Get bid history
- `POST /api/bids` - Place a bid (Buyer only)

### Watchlist

- `GET /api/watchlist` - Get user's watchlist (Buyer only)
- `POST /api/watchlist` - Add artwork to watchlist (Buyer only)
- `DELETE /api/watchlist/{artworkId}` - Remove from watchlist (Buyer only)

### Notifications

- `GET /api/notifications` - Get all notifications
- `PUT /api/notifications/{id}/read` - Mark notification as read
- `PUT /api/notifications/read-all` - Mark all as read

### Admin

- `GET /api/admin/artists/pending` - Get pending artist approvals (Admin only)
- `PUT /api/admin/artists/{id}/approve` - Approve artist (Admin only)
- `PUT /api/admin/artists/{id}/reject` - Reject artist (Admin only)
- `GET /api/admin/artworks/pending` - Get pending artworks (Admin only)
- `PUT /api/admin/artworks/{id}/approve` - Approve artwork (Admin only)
- `PUT /api/admin/artworks/{id}/reject` - Reject artwork (Admin only)

## Default Admin Account

- **Username:** admin
- **Email:** admin@artauction.com
- **Password:** Admin@123

## User Roles

1. **Admin** - Approve artists and moderate artworks
2. **Artist** - Create and manage artworks (requires approval)
3. **Buyer** - Browse, bid, and manage watchlist

## Key Features

✅ JWT Authentication & Authorization
✅ Role-based Access Control
✅ Entity Framework Core with Code-first approach
✅ Comprehensive API documentation with Swagger
✅ Validation and error handling
✅ CORS support for React frontend
✅ Database seeding with default data
✅ Notification system
✅ Auction management with bid tracking
✅ Watchlist functionality

## Environment Configuration

The API uses environment-based configuration:

```bash
# Development
dotnet run --environment Development

# Production
dotnet ef database update --environment Production
dotnet run --environment Production
```

## Database Models

- **ApplicationUser** - Extended Identity user with role and approval status
- **Artwork** - Main artwork entity with pricing and auction details
- **Bid** - Bid entries with amount and timestamp
- **Category** - Artwork categories
- **Tag** - Artwork tags
- **WatchlistItem** - User's watchlist items
- **Notification** - User notifications
- **AuctionResult** - Final results of auctions

## Frontend Integration

Configure CORS in `appsettings.json`:

```json
"Cors": {
  "AllowedOrigin": "http://localhost:3000"
}
```

## Next Steps

- Member 2: Implement remaining API endpoints (Auction Extensions, Results)
- Member 3: Implement background jobs for auction completion
- Member 4: Add payment processing
- Member 5: Implement real-time notifications with SignalR
