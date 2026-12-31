using TripPlanner.Models;

namespace TripPlanner.ViewModels
{
    public class TripDetailsViewModel
    {
        public required Trip Trip { get; set; }

        public bool CanManageTrip { get; set; }

        public bool IsOrganizer { get; set; }

        public bool CanComment { get; set; }

        public string CurrentUserId { get; set; } = string.Empty;

        public AiTripSummary? LatestAiSummary { get; set; }

        public int AiSummariesCount { get; set; }
    }
}
