using TripPlanner.Models;

namespace TripPlanner.ViewModels
{
    public class DashboardViewModel
    {
        public string UserDisplayName { get; set; } = string.Empty;

        public string CurrentUserId { get; set; } = string.Empty;

        public ActivityStatus? SelectedStatus { get; set; }

        public bool OnlyAssignedToMe { get; set; }

        public int TotalActivitiesCount { get; set; }

        public int TodoCount { get; set; }

        public int InProgressCount { get; set; }

        public int CompletedCount { get; set; }

        public int UpcomingDeadlineCount => UpcomingDeadlineActivities.Count;

        public List<Trip> UpcomingTrips { get; set; } = new();

        public List<Activity> UpcomingDeadlineActivities { get; set; } = new();

        public List<Activity> TodoActivities { get; set; } = new();

        public List<Activity> InProgressActivities { get; set; } = new();

        public List<Activity> CompletedActivities { get; set; } = new();
    }
}
