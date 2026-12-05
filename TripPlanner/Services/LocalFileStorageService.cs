using Microsoft.Extensions.Options;
using TripPlanner.Models;

namespace TripPlanner.Services
{
    public class LocalFileStorageService(
        IWebHostEnvironment environment,
        IOptions<FileStorageOptions> options,
        ILogger<LocalFileStorageService> logger) : IFileStorageService
    {
        private const string UploadsFolderName = "uploads";

        private static readonly Dictionary<string, string[]> AllowedImageTypes = new(StringComparer.OrdinalIgnoreCase)
        {
            [".jpg"] = ["image/jpeg"],
            [".jpeg"] = ["image/jpeg"],
            [".png"] = ["image/png"],
            [".gif"] = ["image/gif"],
            [".webp"] = ["image/webp"]
        };

        private static readonly Dictionary<string, string[]> AllowedVideoTypes = new(StringComparer.OrdinalIgnoreCase)
        {
            [".mp4"] = ["video/mp4"],
            [".webm"] = ["video/webm"],
            [".mov"] = ["video/quicktime"]
        };

        private readonly FileStorageOptions _options = options.Value;

        public async Task<FileStorageResult> SaveFileAsync(
            IFormFile? file,
            MediaType? expectedType = null,
            CancellationToken cancellationToken = default)
        {
            if (file is null || file.Length == 0)
            {
                return FileStorageResult.Failure("Te rugăm să selectezi un fișier valid (nevid).");
            }

            if (expectedType == MediaType.VideoEmbed)
            {
                return FileStorageResult.Failure("Tipul VideoEmbed folosește un URL extern, nu încărcare locală.");
            }

            var extension = Path.GetExtension(file.FileName);
            if (string.IsNullOrWhiteSpace(extension))
            {
                return FileStorageResult.Failure("Fișierul trebuie să aibă o extensie validă.");
            }

            var detectedType = ResolveAndValidateType(extension, file.ContentType, expectedType, out var typeError);
            if (detectedType is null)
            {
                return FileStorageResult.Failure(typeError!);
            }

            var maxSizeBytes = detectedType == MediaType.Image
                ? _options.MaxImageSizeBytes
                : _options.MaxVideoSizeBytes;

            if (file.Length > maxSizeBytes)
            {
                var maxMb = maxSizeBytes / (1024d * 1024d);
                return FileStorageResult.Failure(
                    $"Fișierul depășește dimensiunea maximă admisă ({maxMb:0.#} MB).");
            }

            var uploadsRoot = GetUploadsRootPath();
            Directory.CreateDirectory(uploadsRoot);

            var uniqueFileName = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
            var fullPath = Path.Combine(uploadsRoot, uniqueFileName);

            await using var stream = new FileStream(fullPath, FileMode.CreateNew);
            await file.CopyToAsync(stream, cancellationToken);

            var relativePath = $"/{UploadsFolderName}/{uniqueFileName}";
            logger.LogInformation("Fișier salvat local la {RelativePath} ({Size} bytes).", relativePath, file.Length);

            return FileStorageResult.Success(relativePath, detectedType.Value);
        }

        public void DeleteFile(string? relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
            {
                return;
            }

            if (Uri.TryCreate(relativePath, UriKind.Absolute, out _))
            {
                return;
            }

            var trimmed = relativePath.TrimStart('/', '\\').Replace('\\', '/');
            var prefix = $"{UploadsFolderName}/";
            if (!trimmed.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var fileNamePart = trimmed[prefix.Length..];
            if (string.IsNullOrWhiteSpace(fileNamePart))
            {
                return;
            }

            var uploadsRoot = Path.GetFullPath(GetUploadsRootPath());
            var uploadsRootWithSep = uploadsRoot.EndsWith(Path.DirectorySeparatorChar)
                ? uploadsRoot
                : uploadsRoot + Path.DirectorySeparatorChar;

            var candidatePath = Path.GetFullPath(Path.Combine(uploadsRoot, fileNamePart));
            if (!candidatePath.StartsWith(uploadsRootWithSep, StringComparison.OrdinalIgnoreCase))
            {
                logger.LogWarning("Tentativă blocată de ștergere în afara directorului uploads: {Path}", relativePath);
                return;
            }

            if (File.Exists(candidatePath))
            {
                File.Delete(candidatePath);
                logger.LogInformation("Fișier șters din stocarea locală: {RelativePath}", relativePath);
            }
        }

        private string GetUploadsRootPath()
        {
            var webRoot = string.IsNullOrWhiteSpace(environment.WebRootPath)
                ? Path.Combine(environment.ContentRootPath, "wwwroot")
                : environment.WebRootPath;

            return Path.Combine(webRoot, UploadsFolderName);
        }

        private static MediaType? ResolveAndValidateType(
            string extension,
            string? contentType,
            MediaType? expectedType,
            out string? errorMessage)
        {
            var normalizedContentType = contentType?.Split(';')[0].Trim() ?? string.Empty;

            var isAllowedImage = AllowedImageTypes.TryGetValue(extension, out var imageMimes)
                && imageMimes.Contains(normalizedContentType, StringComparer.OrdinalIgnoreCase);

            var isAllowedVideo = AllowedVideoTypes.TryGetValue(extension, out var videoMimes)
                && videoMimes.Contains(normalizedContentType, StringComparer.OrdinalIgnoreCase);

            if (expectedType == MediaType.Image)
            {
                if (!isAllowedImage)
                {
                    errorMessage = "Format invalid pentru imagine. Formate permise: .jpg, .jpeg, .png, .gif, .webp.";
                    return null;
                }

                errorMessage = null;
                return MediaType.Image;
            }

            if (expectedType == MediaType.VideoUpload)
            {
                if (!isAllowedVideo)
                {
                    errorMessage = "Format invalid pentru video. Formate permise: .mp4, .webm, .mov.";
                    return null;
                }

                errorMessage = null;
                return MediaType.VideoUpload;
            }

            if (isAllowedImage)
            {
                errorMessage = null;
                return MediaType.Image;
            }

            if (isAllowedVideo)
            {
                errorMessage = null;
                return MediaType.VideoUpload;
            }

            errorMessage = "Tip de fișier neacceptat. Sunt permise doar imagini (.jpg, .jpeg, .png, .gif, .webp) și videoclipuri (.mp4, .webm, .mov).";
            return null;
        }
    }
}
