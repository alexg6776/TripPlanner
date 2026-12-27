namespace TripPlanner.Services
{
    public class AiSummaryOptions
    {
        public const string SectionName = "AiSummary";

        public string Provider { get; set; } = "OpenAI";

        public string Model { get; set; } = "gpt-4o-mini";

        public string Endpoint { get; set; } = string.Empty;

        public string ApiKey { get; set; } = string.Empty;

        public int TimeoutSeconds { get; set; } = 30;

        public int MaxTokens { get; set; } = 600;

        public double Temperature { get; set; } = 0.4;
    }
}
