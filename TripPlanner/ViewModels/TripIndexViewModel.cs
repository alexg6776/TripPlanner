namespace TripPlanner.ViewModels
{
    public class TripIndexViewModel
    {
        public const int DefaultPageSize = 6;

        public List<TripListItemViewModel> Trips { get; set; } = [];

        public string CurrentUserId { get; set; } = string.Empty;

        public int CurrentPage { get; set; } = 1;

        public int PageSize { get; set; } = DefaultPageSize;

        public int TotalCount { get; set; }

        public int TotalPages => TotalCount == 0
            ? 1
            : (int)Math.Ceiling(TotalCount / (double)PageSize);

        public bool HasPreviousPage => CurrentPage > 1;

        public bool HasNextPage => CurrentPage < TotalPages;

        public int FirstItemIndex => TotalCount == 0 ? 0 : ((CurrentPage - 1) * PageSize) + 1;

        public int LastItemIndex => Math.Min(CurrentPage * PageSize, TotalCount);
    }

    public class TripListItemViewModel
    {
        public int Id { get; set; }

        public string Title { get; set; } = string.Empty;

        public string Destination { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public DateTime StartDate { get; set; }

        public DateTime EndDate { get; set; }

        public string OrganizerId { get; set; } = string.Empty;

        public int ParticipantsCount { get; set; }

        public int ActivitiesCount { get; set; }
    }
}
