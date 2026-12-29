namespace TripPlanner.ViewModels
{
    public class AdminUsersViewModel
    {
        public string CurrentAdminId { get; set; } = string.Empty;

        public string? SearchQuery { get; set; }

        public int TotalUsersCount { get; set; }

        public int AdminsCount { get; set; }

        public int LockedOutCount { get; set; }

        public List<AdminUserItemViewModel> Users { get; set; } = new();
    }

    public class AdminUserItemViewModel
    {
        public string Id { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public bool IsAdmin { get; set; }

        public bool IsLockedOut { get; set; }

        public int OrganizedTripsCount { get; set; }

        public int ParticipationsCount { get; set; }

        public int CommentsCount { get; set; }

        public List<string> Roles { get; set; } = new();
    }
}
