using System.Diagnostics.CodeAnalysis;

namespace ArtAuction.API.Services;

public interface IImageService
{
    Task<string> UploadImageAsync(IFormFile file);
    Task<List<string>> UploadMultipleImagesAsync(List<IFormFile> files);
    Task DeleteImageAsync(string imageUrl);
}

public class ImageService : IImageService
{
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<ImageService> _logger;
    
    private readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
    private readonly long MaxFileSize = 5 * 1024 * 1024; // 5 MB
    private const string ImageDirectory = "images";

    public ImageService(IWebHostEnvironment environment, ILogger<ImageService> logger)
    {
        _environment = environment;
        _logger = logger;
    }

    public async Task<string> UploadImageAsync(IFormFile file)
    {
        if (file == null || file.Length == 0)
            throw new ArgumentException("No file provided");

        ValidateFile(file);
        
        var fileName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName).ToLower()}";
        var filePath = await SaveFileAsync(file, fileName);
        
        _logger.LogInformation($"Image uploaded successfully: {fileName}");
        return $"/{ImageDirectory}/{fileName}";
    }

    public async Task<List<string>> UploadMultipleImagesAsync(List<IFormFile> files)
    {
        if (files == null || files.Count == 0)
            throw new ArgumentException("No files provided");

        if (files.Count > 10)
            throw new ArgumentException("Maximum 10 images allowed per upload");

        var uploadedUrls = new List<string>();

        foreach (var file in files)
        {
            var url = await UploadImageAsync(file);
            uploadedUrls.Add(url);
        }

        return uploadedUrls;
    }

    public Task DeleteImageAsync(string imageUrl)
    {
        try
        {
            if (string.IsNullOrEmpty(imageUrl))
                return Task.CompletedTask;

            var fileName = Path.GetFileName(imageUrl);
            var filePath = Path.Combine(_environment.WebRootPath, ImageDirectory, fileName);

            if (File.Exists(filePath))
            {
                File.Delete(filePath);
                _logger.LogInformation($"Image deleted: {fileName}");
            }

            return Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error deleting image: {ex.Message}");
            return Task.CompletedTask; // Don't throw, just log
        }
    }

    private void ValidateFile(IFormFile file)
    {
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        
        if (!AllowedExtensions.Contains(extension))
            throw new ArgumentException("Invalid file type. Allowed: JPG, PNG, WEBP, GIF");

        if (file.Length > MaxFileSize)
            throw new ArgumentException($"File size exceeds {MaxFileSize / (1024 * 1024)}MB limit");
    }

    private async Task<string> SaveFileAsync(IFormFile file, string fileName)
    {
        var dirPath = Path.Combine(_environment.WebRootPath, ImageDirectory);

        if (!Directory.Exists(dirPath))
            Directory.CreateDirectory(dirPath);

        var filePath = Path.Combine(dirPath, fileName);

        await using var stream = new FileStream(filePath, FileMode.Create);
        await file.CopyToAsync(stream);

        return filePath;
    }
}
