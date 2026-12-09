namespace TripPlanner.Services
{
    public class FileStorageOptions
    {
        public const string SectionName = "FileStorage";

        public long MaxImageSizeBytes { get; set; } = 5 * 1024 * 1024;

        public long MaxVideoSizeBytes { get; set; } = 25 * 1024 * 1024;
    }
}
