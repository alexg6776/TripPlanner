using TripPlanner.Models;

namespace TripPlanner.Services
{
    public interface IAiTripSummaryService
    {
        Task<AiSummaryResult> GenerateSummaryAsync(Trip trip, CancellationToken cancellationToken = default);
    }
}
