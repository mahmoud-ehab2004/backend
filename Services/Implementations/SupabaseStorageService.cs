using System.Security.Cryptography;
using Supabase;
using UniLMS.API.Services.Interfaces;

namespace UniLMS.API.Services.Implementations;

public class SupabaseStorageService : IFileStorageService
{
    private readonly Supabase.Client _supabase;
    private readonly ILogger<SupabaseStorageService> _logger;

    public SupabaseStorageService(Supabase.Client supabase, ILogger<SupabaseStorageService> logger)
    {
        _supabase = supabase;
        _logger = logger;
    }

    public async Task<(string url, string hash)> UploadAsync(
        IFormFile file, string bucket, string folder)
    {
        using var memoryStream = new MemoryStream();
        await file.CopyToAsync(memoryStream);
        var fileBytes = memoryStream.ToArray();

        // Compute SHA-256 hash
        var hashBytes = SHA256.HashData(fileBytes);
        var hash = Convert.ToHexString(hashBytes).ToLower();

        // Upload to Supabase Storage
        var filePath = $"{folder}/{Guid.NewGuid()}_{file.FileName}";

        await _supabase.Storage
            .From(bucket)
            .Upload(fileBytes, filePath, new Supabase.Storage.FileOptions
            {
                ContentType = file.ContentType
            });

        // Get public URL
        var url = _supabase.Storage
            .From(bucket)
            .GetPublicUrl(filePath);

        return (url, hash);
    }

    public async Task DeleteAsync(string fileUrl, string bucket)
    {
        try
        {
            // Extract path from URL
            var uri = new Uri(fileUrl);
            var pathSegments = uri.AbsolutePath.Split($"/storage/v1/object/public/{bucket}/");
            if (pathSegments.Length > 1)
            {
                var filePath = pathSegments[1];
                await _supabase.Storage
                    .From(bucket)
                    .Remove(new List<string> { filePath });
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete file from storage: {Url}", fileUrl);
        }
    }
}
