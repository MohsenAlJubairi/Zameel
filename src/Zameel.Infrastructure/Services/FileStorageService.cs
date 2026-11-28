using Microsoft.AspNetCore.Hosting;
using Zameel.Application.Common;
using Zameel.Application.Interfaces;
using Zameel.Domain.Constants;

namespace Zameel.Infrastructure.Services;

public class FileStorageService : IFileStorageService
{
    private readonly IWebHostEnvironment _environment;
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp"
    };

    public FileStorageService(IWebHostEnvironment environment)
    {
        _environment = environment;
    }

    public async Task<ServiceResult<string>> SaveFileAsync(Stream fileStream, string originalFileName, string folderName, CancellationToken cancellationToken = default)
    {
        if (fileStream == null || fileStream.Length == 0)
        {
            return ServiceResult<string>.Fail(AppMessages.InvalidImageFormat);
        }

        if (fileStream.Length > SystemConstants.MaxImageFileSizeInBytes)
        {
            return ServiceResult<string>.Fail(AppMessages.ImageSizeExceeded);
        }

        var extension = Path.GetExtension(originalFileName)?.ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(extension) || !AllowedExtensions.Contains(extension))
        {
            return ServiceResult<string>.Fail(AppMessages.InvalidImageFormat);
        }

        // Security Hardening: Validate file magic bytes to prevent renamed malicious payloads
        byte[] header = new byte[12];
        var originalPosition = fileStream.CanSeek ? fileStream.Position : 0;
        int bytesRead = await fileStream.ReadAsync(header.AsMemory(0, header.Length), cancellationToken);

        if (fileStream.CanSeek)
        {
            fileStream.Position = originalPosition;
        }

        if (bytesRead < 4 || !IsValidImageHeader(header, extension))
        {
            return ServiceResult<string>.Fail(AppMessages.InvalidImageFormat);
        }

        // WebRootPath fallback if running outside standard web host
        var webRoot = _environment.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
        var targetDirectory = Path.Combine(webRoot, "uploads", folderName);

        if (!Directory.Exists(targetDirectory))
        {
            Directory.CreateDirectory(targetDirectory);
        }

        var uniqueFileName = $"{Guid.NewGuid():N}{extension}";
        var fullPath = Path.Combine(targetDirectory, uniqueFileName);

        using (var outputStream = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            await fileStream.CopyToAsync(outputStream, cancellationToken);
        }

        var relativePath = $"/uploads/{folderName}/{uniqueFileName}";
        return ServiceResult<string>.Success(relativePath);
    }

    private static bool IsValidImageHeader(byte[] header, string extension)
    {
        if (header.Length < 4) return false;

        // JPEG: FF D8 FF
        if (extension is ".jpg" or ".jpeg")
        {
            return header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;
        }

        // PNG: 89 50 4E 47
        if (extension == ".png")
        {
            return header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47;
        }

        // WebP: RIFF (bytes 0..3) and WEBP (bytes 8..11)
        if (extension == ".webp")
        {
            if (header.Length < 12) return false;
            bool isRiff = header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46;
            bool isWebp = header[8] == 0x57 && header[9] == 0x42 && header[10] == 0x45 && header[11] == 0x50;
            return isRiff && isWebp;
        }

        return false;
    }

    public Task<ServiceResult<bool>> DeleteFileAsync(string relativeFilePath, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(relativeFilePath))
        {
            return Task.FromResult(ServiceResult<bool>.Success(true));
        }

        try
        {
            var webRoot = _environment.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            var cleanRelative = relativeFilePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
            var fullPath = Path.Combine(webRoot, cleanRelative);

            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }

            return Task.FromResult(ServiceResult<bool>.Success(true));
        }
        catch (Exception)
        {
            // Logging can be done here, return success to not block user flow
            return Task.FromResult(ServiceResult<bool>.Success(false));
        }
    }
}
