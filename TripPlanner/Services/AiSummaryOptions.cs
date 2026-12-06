namespace TripPlanner.Services
{
    public class AiSummaryOptions
    {
        public const string SectionName = "AiSummary";

        public string Provider { get; set; } = "OpenAI";

        public string Model { get; set; } = "gpt-4o-mini";

        public string ApiKey { get; set; } = string.Empty;
    }
}
