using TripPlanner.Models;

namespace TripPlanner.ViewModels
{
    public class ActivityDetailsViewModel
    {
        public Activity Activity { get; set; } = null!;

        public bool CanManageActivity { get; set; }

        public bool CanComment { get; set; }

        public long MaxImageSizeBytes { get; set; }

        public long MaxVideoSizeBytes { get; set; }
    }
}
