using TripPlanner.Models;

namespace TripPlanner.ViewModels
{
    public class AdminResourcesViewModel
    {
        public string ActiveTab { get; set; } = "trips";

        public List<Trip> Trips { get; set; } = new();

        public List<Activity> Activities { get; set; } = new();

        public List<Comment> Comments { get; set; } = new();
    }
}
