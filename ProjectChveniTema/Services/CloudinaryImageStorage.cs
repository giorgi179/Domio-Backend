using CloudinaryDotNet;
using CloudinaryDotNet.Actions;

namespace ProjectChveniTema.Services;

public sealed class CloudinaryImageStorage(IConfiguration configuration)
{
    private Cloudinary? _cloudinary;

    public async Task<(string Url, string PublicId)> UploadAsync(
        IFormFile file,
        Guid productId,
        string extension,
        CancellationToken cancellationToken)
    {
        string publicId = $"products/{productId:N}/{Guid.NewGuid():N}";
        await using var stream = file.OpenReadStream();
        var result = await GetCloudinary().UploadAsync(new ImageUploadParams
        {
            File = new FileDescription($"{Guid.NewGuid():N}{extension}", stream),
            PublicId = publicId,
            Overwrite = false,
            UniqueFilename = false,
            UseFilename = false
        }, cancellationToken);

        if (result.Error != null)
            throw new InvalidOperationException($"Cloudinary image upload failed: {result.Error.Message}");

        return (result.SecureUrl?.ToString()
            ?? throw new InvalidOperationException("Cloudinary returned no secure image URL."), result.PublicId);
    }

    public async Task DeleteAsync(string publicId)
    {
        var result = await GetCloudinary().DestroyAsync(new DeletionParams(publicId)
        {
            ResourceType = ResourceType.Image,
            Invalidate = true
        });

        if (result.Error != null)
            throw new InvalidOperationException($"Cloudinary image deletion failed: {result.Error.Message}");
    }

    private Cloudinary GetCloudinary()
    {
        if (_cloudinary != null)
            return _cloudinary;

        string? cloudName = configuration["Cloudinary:CloudName"];
        string? apiKey = configuration["Cloudinary:ApiKey"];
        string? apiSecret = configuration["Cloudinary:ApiSecret"];
        if (string.IsNullOrWhiteSpace(cloudName)
            || string.IsNullOrWhiteSpace(apiKey)
            || string.IsNullOrWhiteSpace(apiSecret))
        {
            throw new InvalidOperationException(
                "Cloudinary is not configured. Set Cloudinary:CloudName, Cloudinary:ApiKey, and Cloudinary:ApiSecret using User Secrets.");
        }

        _cloudinary = new Cloudinary(new Account(cloudName, apiKey, apiSecret));
        return _cloudinary;
    }
}
