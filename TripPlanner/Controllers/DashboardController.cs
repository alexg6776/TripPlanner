using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TripPlanner.Data;
using TripPlanner.Models;
using TripPlanner.ViewModels;

namespace TripPlanner.Controllers
{
    [Authorize]
    public class DashboardController(
        ApplicationDbContext context,
        UserManager<IdentityUser> userManager) : Controller
    {
        [HttpGet]
        public async Task<IActionResult> Index(ActivityStatus? status = null, bool onlyAssigned = false)
        {
            var userId = userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
            {
                return Challenge();
            }

            var today = DateTime.Today;
            var now = DateTime.Now;
            var deadlineCutoff = now.AddDays(7);

            var involvedTrips = await context.Trips
                .Include(t => t.Organizer)
                .Include(t => t.Participants)
                .Include(t => t.Activities)
                .Where(t => t.OrganizerId == userId || t.Participants.Any(p => p.UserId == userId))
                .OrderBy(t => t.StartDate)
                .ToListAsync();

            var upcomingTrips = involvedTrips
                .Where(t => t.EndDate.Date >= today)
                .OrderBy(t => t.StartDate)
                .ToList();

            var involvedTripIds = involvedTrips.Select(t => t.Id).ToList();

            var activitiesQuery = context.Activities
                .Include(a => a.Trip)
                .Include(a => a.AssignedUser)
                .Where(a => a.AssignedUserId == userId || involvedTripIds.Contains(a.TripId));

            if (onlyAssigned)
            {
                activitiesQuery = activitiesQuery.Where(a => a.AssignedUserId == userId);
            }

            var allActivities = await activitiesQuery
                .OrderBy(a => a.EndDate)
                .ThenBy(a => a.StartDate)
                .ToListAsync();

            var upcomingDeadlines = allActivities
                .Where(a => a.Status != ActivityStatus.Completed && a.EndDate <= deadlineCutoff)
                .OrderBy(a => a.EndDate)
                .ToList();

            var viewModel = new DashboardViewModel
            {
                UserDisplayName = User.Identity?.Name ?? "Utilizator",
                CurrentUserId = userId,
                SelectedStatus = status,
                OnlyAssignedToMe = onlyAssigned,
                TotalActivitiesCount = allActivities.Count,
                TodoCount = allActivities.Count(a => a.Status == ActivityStatus.Todo),
                InProgressCount = allActivities.Count(a => a.Status == ActivityStatus.InProgress),
                CompletedCount = allActivities.Count(a => a.Status == ActivityStatus.Completed),
                UpcomingTrips = upcomingTrips,
                UpcomingDeadlineActivities = upcomingDeadlines,
                TodoActivities = allActivities
                    .Where(a => a.Status == ActivityStatus.Todo)
                    .OrderBy(a => a.EndDate)
                    .ThenBy(a => a.StartDate)
                    .ToList(),
                InProgressActivities = allActivities
                    .Where(a => a.Status == ActivityStatus.InProgress)
                    .OrderBy(a => a.EndDate)
                    .ThenBy(a => a.StartDate)
                    .ToList(),
                CompletedActivities = allActivities
                    .Where(a => a.Status == ActivityStatus.Completed)
                    .OrderByDescending(a => a.EndDate)
                    .ToList()
            };

            return View(viewModel);
        }
    }
}
