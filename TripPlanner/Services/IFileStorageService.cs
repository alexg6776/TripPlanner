using TripPlanner.Models;

namespace TripPlanner.Services
{
    public interface IFileStorageService
    {
        Task<FileStorageResult> SaveFileAsync(
            IFormFile? file,
            MediaType? expectedType = null,
            CancellationToken cancellationToken = default);

        void DeleteFile(string? relativePath);
    }
}
