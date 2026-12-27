namespace TripPlanner.Services
{
    public sealed class AiSummaryResult
    {
        public bool Succeeded { get; init; }

        public bool IsNoActivity { get; init; }

        public string? Content { get; init; }

        public string? ErrorMessage { get; init; }

        public static AiSummaryResult Success(string content) => new()
        {
            Succeeded = true,
            Content = content
        };

        public static AiSummaryResult NoActivity(string message) => new()
        {
            Succeeded = true,
            IsNoActivity = true,
            Content = message
        };

        public static AiSummaryResult Failure(string errorMessage) => new()
        {
            Succeeded = false,
            ErrorMessage = errorMessage
        };
    }
}
