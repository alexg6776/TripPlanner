using System.Globalization;
using System.Text;
using TripPlanner.Models;

namespace TripPlanner.Services
{
    public class TripSummaryPromptBuilder : ITripSummaryPromptBuilder
    {
        private static readonly CultureInfo RomanianCulture = CultureInfo.GetCultureInfo("ro-RO");

        private const string DefaultSystemPrompt =
            "Ești un asistent AI pentru aplicația TripPlanner care redactează rezumate scurte și clare în limba română pentru călătorii în grup. " +
            "Pe baza activităților furnizate, generează un raport concis (maxim 150-200 de cuvinte) care să includă: " +
            "1) prezentarea pe scurt a activităților ordonate pe zile, " +
            "2) ce este deja finalizat, " +
            "3) ce mai rămâne de făcut (de exemplu: „Mai sunt 2 activități nefinalizate: ...”). " +
            "Nu inventa activități, date sau detalii care nu apar în lista primită.";

        public TripSummaryPrompt BuildPrompt(Trip trip)
        {
            ArgumentNullException.ThrowIfNull(trip);

            var orderedActivities = (trip.Activities ?? [])
                .OrderBy(a => a.StartDate)
                .ThenBy(a => a.EndDate)
                .ThenBy(a => a.Title, StringComparer.CurrentCultureIgnoreCase)
                .ToList();

            var completedActivities = orderedActivities.Where(a => a.Status == ActivityStatus.Completed).ToList();
            var inProgressActivities = orderedActivities.Where(a => a.Status == ActivityStatus.InProgress).ToList();
            var todoActivities = orderedActivities.Where(a => a.Status == ActivityStatus.Todo).ToList();
            var pendingActivities = orderedActivities.Where(a => a.Status != ActivityStatus.Completed).ToList();

            var sb = new StringBuilder();
            sb.AppendLine($"Călătorie: {trip.Title}");
            sb.AppendLine($"Destinație: {trip.Destination}");
            sb.AppendLine($"Perioadă: {trip.StartDate:dd.MM.yyyy} – {trip.EndDate:dd.MM.yyyy}");

            if (!string.IsNullOrWhiteSpace(trip.Description))
            {
                sb.AppendLine($"Descriere: {trip.Description.Trim()}");
            }

            if (trip.Participants is { Count: > 0 })
            {
                sb.AppendLine($"Număr participanți: {trip.Participants.Count}");
            }

            sb.AppendLine();

            if (orderedActivities.Count == 0)
            {
                sb.AppendLine("Nu există activități înregistrate pentru această călătorie.");
                return new TripSummaryPrompt(
                    DefaultSystemPrompt,
                    sb.ToString().TrimEnd(),
                    HasActivities: false,
                    CompletedCount: 0,
                    InProgressCount: 0,
                    TodoCount: 0);
            }

            sb.AppendLine("Activități ordonate pe zile:");
            var dayGroups = orderedActivities.GroupBy(a => a.StartDate.Date).OrderBy(g => g.Key);
            var dayIndex = 1;

            foreach (var dayGroup in dayGroups)
            {
                var dayName = dayGroup.Key.ToString("dddd, dd.MM.yyyy", RomanianCulture);
                sb.AppendLine($"Ziua {dayIndex} ({dayName}):");

                foreach (var activity in dayGroup)
                {
                    var timeRange = activity.StartDate.Date == activity.EndDate.Date
                        ? $"{activity.StartDate:HH:mm}–{activity.EndDate:HH:mm}"
                        : $"{activity.StartDate:dd.MM HH:mm}–{activity.EndDate:dd.MM HH:mm}";
                    var assignee = activity.AssignedUser?.Email ?? "Neatribuită";
                    var statusLabel = activity.Status.GetDisplayName();

                    sb.Append($"  - [{timeRange}] {activity.Title} | Status: {statusLabel} | Responsabil: {assignee}");

                    if (!string.IsNullOrWhiteSpace(activity.Description))
                    {
                        sb.Append($" | Detalii: {activity.Description.Trim()}");
                    }

                    sb.AppendLine();
                }

                dayIndex++;
            }

            sb.AppendLine();
            sb.AppendLine($"Rezumat progres ({completedActivities.Count}/{orderedActivities.Count} finalizate):");

            if (completedActivities.Count > 0)
            {
                sb.AppendLine($"Finalizate ({completedActivities.Count}):");
                foreach (var activity in completedActivities)
                {
                    sb.AppendLine($"  - {activity.Title}");
                }
            }
            else
            {
                sb.AppendLine("Finalizate (0): Nicio activitate finalizată încă.");
            }

            if (pendingActivities.Count > 0)
            {
                sb.AppendLine($"Rămase de făcut / În desfășurare ({pendingActivities.Count}):");
                foreach (var activity in pendingActivities)
                {
                    sb.AppendLine($"  - {activity.Title} ({activity.Status.GetDisplayName()}, termen: {activity.EndDate:dd.MM.yyyy HH:mm})");
                }
            }
            else
            {
                sb.AppendLine("Rămase de făcut (0): Toate activitățile sunt finalizate.");
            }

            sb.AppendLine();
            sb.AppendLine("Te rog să redactezi rezumatul itinerarului pe baza datelor de mai sus.");

            return new TripSummaryPrompt(
                DefaultSystemPrompt,
                sb.ToString().TrimEnd(),
                HasActivities: true,
                CompletedCount: completedActivities.Count,
                InProgressCount: inProgressActivities.Count,
                TodoCount: todoActivities.Count);
        }
    }
}
