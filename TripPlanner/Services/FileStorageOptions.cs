namespace TripPlanner.Services
{
    public class FileStorageOptions
    {
        public const string SectionName = "FileStorage";

        public long MaxImageSizeBytes { get; set; } = 5 * 1024 * 1024; // 5 MB

        public long MaxVideoSizeBytes { get; set; } = 25 * 1024 * 1024; // 25 MB
    }
}
