using TripPlanner.Models;

namespace TripPlanner.ViewModels
{
    public class MyActivitiesViewModel
    {
        public ActivityStatus? SelectedStatus { get; set; }

        public int TotalCount { get; set; }

        public int TodoCount { get; set; }

        public int InProgressCount { get; set; }

        public int CompletedCount { get; set; }

        public List<TripActivitiesGroupViewModel> TripGroups { get; set; } = new();
    }

    public class TripActivitiesGroupViewModel
    {
        public required Trip Trip { get; set; }

        public List<Activity> Activities { get; set; } = new();
    }
}
