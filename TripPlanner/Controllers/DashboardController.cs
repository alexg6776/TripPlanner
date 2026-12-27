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
        public async Task<IActionResult> Index(ActivityStatus? status = null)
        {
            var userId = userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
            {
                return Challenge();
            }

            var today = DateTime.Today;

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

            var currentActivities = await context.Activities
                .Include(a => a.Trip)
                .Include(a => a.AssignedUser)
                .Where(a => a.AssignedUserId == userId || involvedTripIds.Contains(a.TripId))
                .OrderBy(a => a.StartDate)
                .ThenBy(a => a.EndDate)
                .ToListAsync();

            var viewModel = new DashboardViewModel
            {
                UserDisplayName = User.Identity?.Name ?? "Utilizator",
                CurrentUserId = userId,
                SelectedStatus = status,
                UpcomingTrips = upcomingTrips,
                TodoActivities = currentActivities
                    .Where(a => a.Status == ActivityStatus.Todo)
                    .ToList(),
                InProgressActivities = currentActivities
                    .Where(a => a.Status == ActivityStatus.InProgress)
                    .ToList(),
                CompletedActivities = currentActivities
                    .Where(a => a.Status == ActivityStatus.Completed)
                    .ToList()
            };

            return View(viewModel);
        }
    }
}
