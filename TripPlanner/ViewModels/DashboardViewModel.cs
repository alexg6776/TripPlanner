using TripPlanner.Models;

namespace TripPlanner.ViewModels
{
    public class DashboardViewModel
    {
        public string UserDisplayName { get; set; } = string.Empty;

        public string CurrentUserId { get; set; } = string.Empty;

        public ActivityStatus? SelectedStatus { get; set; }

        public List<Trip> UpcomingTrips { get; set; } = new();

        public List<Activity> UpcomingDeadlineActivities { get; set; } = new();

        public List<Activity> TodoActivities { get; set; } = new();

        public List<Activity> InProgressActivities { get; set; } = new();

        public List<Activity> CompletedActivities { get; set; } = new();
    }
}
