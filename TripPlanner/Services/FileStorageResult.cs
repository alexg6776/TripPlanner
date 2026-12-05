using TripPlanner.Models;

namespace TripPlanner.Services
{
    public sealed record FileStorageResult(
        bool Succeeded,
        string? RelativePath = null,
        MediaType? MediaType = null,
        string? ErrorMessage = null)
    {
        public static FileStorageResult Success(string relativePath, MediaType mediaType) =>
            new(true, relativePath, mediaType);

        public static FileStorageResult Failure(string errorMessage) =>
            new(false, ErrorMessage: errorMessage);
    }
}
