namespace TripPlanner.ViewModels
{
    public class AddParticipantViewModel
    {
        public int TripId { get; set; }

        public string TripTitle { get; set; } = string.Empty;

        public string? SearchTerm { get; set; }

        public bool HasSearched { get; set; }

        public List<ParticipantCandidateViewModel> Results { get; set; } = [];
    }

    public class ParticipantCandidateViewModel
    {
        public string UserId { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string UserName { get; set; } = string.Empty;

        public bool IsAlreadyParticipant { get; set; }

        public bool IsOrganizer { get; set; }
    }
}
