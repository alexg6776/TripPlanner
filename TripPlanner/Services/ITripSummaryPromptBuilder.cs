using TripPlanner.Models;

namespace TripPlanner.Services
{
    public sealed record TripSummaryPrompt(
        string SystemPrompt,
        string UserPrompt,
        bool HasActivities,
        int CompletedCount,
        int InProgressCount,
        int TodoCount);

    public interface ITripSummaryPromptBuilder
    {
        TripSummaryPrompt BuildPrompt(Trip trip);
    }
}
