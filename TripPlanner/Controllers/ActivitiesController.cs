using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TripPlanner.Authorization;
using TripPlanner.Data;
using TripPlanner.Models;
using TripPlanner.ViewModels;

namespace TripPlanner.Controllers
{
    [Authorize]
    public class ActivitiesController(
        ApplicationDbContext context,
        UserManager<IdentityUser> userManager,
        IAuthorizationService authorizationService) : Controller
    {
        [HttpGet]
        public async Task<IActionResult> MyActivities(ActivityStatus? status = null)
        {
            var userId = userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
            {
                return Challenge();
            }

            var assignedActivities = await context.Activities
                .Include(a => a.Trip)
                    .ThenInclude(t => t!.Organizer)
                .Where(a => a.AssignedUserId == userId)
                .OrderBy(a => a.Trip!.StartDate)
                .ThenBy(a => a.EndDate)
                .ThenBy(a => a.StartDate)
                .ToListAsync();

            var filteredActivities = status.HasValue
                ? assignedActivities.Where(a => a.Status == status.Value).ToList()
                : assignedActivities;

            var tripGroups = filteredActivities
                .Where(a => a.Trip is not null)
                .GroupBy(a => a.Trip!)
                .OrderBy(g => g.Key.StartDate)
                .Select(g => new TripActivitiesGroupViewModel
                {
                    Trip = g.Key,
                    Activities = g.OrderBy(a => a.EndDate).ThenBy(a => a.StartDate).ToList()
                })
                .ToList();

            var viewModel = new MyActivitiesViewModel
            {
                SelectedStatus = status,
                TotalCount = assignedActivities.Count,
                TodoCount = assignedActivities.Count(a => a.Status == ActivityStatus.Todo),
                InProgressCount = assignedActivities.Count(a => a.Status == ActivityStatus.InProgress),
                CompletedCount = assignedActivities.Count(a => a.Status == ActivityStatus.Completed),
                TripGroups = tripGroups
            };

            return View(viewModel);
        }
        [HttpGet]
        public async Task<IActionResult> Create(int tripId)
        {
            var trip = await context.Trips
                .Include(t => t.Participants)
                    .ThenInclude(p => p.User)
                .FirstOrDefaultAsync(t => t.Id == tripId);

            if (trip is null)
            {
                return NotFound();
            }

            var authResult = await authorizationService.AuthorizeAsync(User, trip, AppPolicies.IsTripOrganizer);
            if (!authResult.Succeeded)
            {
                return Forbid();
            }

            var defaultStart = trip.StartDate.Date.AddHours(9);
            var viewModel = new ActivityFormViewModel
            {
                TripId = trip.Id,
                TripTitle = trip.Title,
                Status = ActivityStatus.Todo,
                StartDate = defaultStart,
                EndDate = defaultStart.AddHours(2),
                AvailableParticipants = BuildParticipantSelectList(trip)
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ActivityFormViewModel model)
        {
            var trip = await context.Trips
                .Include(t => t.Participants)
                    .ThenInclude(p => p.User)
                .FirstOrDefaultAsync(t => t.Id == model.TripId);

            if (trip is null)
            {
                return NotFound();
            }

            var authResult = await authorizationService.AuthorizeAsync(User, trip, AppPolicies.IsTripOrganizer);
            if (!authResult.Succeeded)
            {
                return Forbid();
            }

            var assignedUserId = string.IsNullOrWhiteSpace(model.AssignedUserId) ? null : model.AssignedUserId.Trim();
            if (assignedUserId is not null && !IsTripMember(trip, assignedUserId))
            {
                ModelState.AddModelError(nameof(model.AssignedUserId), "Utilizatorul selectat nu este participant al acestei călătorii.");
            }

            if (!ModelState.IsValid)
            {
                model.TripTitle = trip.Title;
                model.AvailableParticipants = BuildParticipantSelectList(trip);
                return View(model);
            }

            var activity = new Activity
            {
                TripId = trip.Id,
                Title = model.Title.Trim(),
                Description = model.Description.Trim(),
                Status = model.Status,
                StartDate = model.StartDate,
                EndDate = model.EndDate,
                AssignedUserId = assignedUserId
            };

            context.Activities.Add(activity);
            await context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Activitatea „{activity.Title}” a fost adăugată.";
            return RedirectToAction("Details", "Trips", new { id = trip.Id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Assign(int activityId, string? assignedUserId)
        {
            var activity = await context.Activities
                .Include(a => a.Trip)
                    .ThenInclude(t => t!.Participants)
                        .ThenInclude(p => p.User)
                .Include(a => a.Trip)
                    .ThenInclude(t => t!.Organizer)
                .FirstOrDefaultAsync(a => a.Id == activityId);

            if (activity is null || activity.Trip is null)
            {
                return NotFound();
            }

            var authResult = await authorizationService.AuthorizeAsync(User, activity.Trip, AppPolicies.IsTripOrganizer);
            if (!authResult.Succeeded)
            {
                return Forbid();
            }

            var normalizedUserId = string.IsNullOrWhiteSpace(assignedUserId) ? null : assignedUserId.Trim();

            if (normalizedUserId is null)
            {
                activity.AssignedUserId = null;
                await context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Activitatea „{activity.Title}” a fost marcată ca neatribuită.";
                return RedirectToAction("Details", "Trips", new { id = activity.TripId }, $"activity-{activity.Id}");
            }

            if (!IsTripMember(activity.Trip, normalizedUserId))
            {
                TempData["ErrorMessage"] = "Utilizatorul selectat nu este participant al acestei călătorii.";
                return RedirectToAction("Details", "Trips", new { id = activity.TripId }, $"activity-{activity.Id}");
            }

            activity.AssignedUserId = normalizedUserId;
            await context.SaveChangesAsync();

            var assigneeEmail = activity.Trip.Participants
                .FirstOrDefault(p => string.Equals(p.UserId, normalizedUserId, StringComparison.Ordinal))?.User?.Email
                ?? activity.Trip.Organizer?.Email
                ?? "participantul selectat";

            TempData["SuccessMessage"] = $"Activitatea „{activity.Title}” a fost atribuită lui {assigneeEmail}.";
            return RedirectToAction("Details", "Trips", new { id = activity.TripId }, $"activity-{activity.Id}");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int activityId, ActivityStatus status, string? returnUrl = null)
        {
            var userId = userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
            {
                return Challenge();
            }

            if (!Enum.IsDefined(typeof(ActivityStatus), status))
            {
                return BadRequest();
            }

            var activity = await context.Activities
                .Include(a => a.Trip)
                .FirstOrDefaultAsync(a => a.Id == activityId);

            if (activity is null || activity.Trip is null)
            {
                return NotFound();
            }

            var authResult = await authorizationService.AuthorizeAsync(User, activity.Trip, AppPolicies.IsTripOrganizer);
            var isAssignedMember = string.Equals(activity.AssignedUserId, userId, StringComparison.Ordinal);

            if (!authResult.Succeeded && !isAssignedMember)
            {
                return Forbid();
            }

            activity.Status = status;
            await context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Statusul activității „{activity.Title}” a fost actualizat la „{status.GetDisplayName()}”.";

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }

            return RedirectToAction("Details", "Trips", new { id = activity.TripId }, $"activity-{activity.Id}");
        }

        private static bool IsTripMember(Trip trip, string userId)
        {
            return string.Equals(trip.OrganizerId, userId, StringComparison.Ordinal)
                || trip.Participants.Any(p => string.Equals(p.UserId, userId, StringComparison.Ordinal));
        }

        private static List<SelectListItem> BuildParticipantSelectList(Trip trip)
        {
            return trip.Participants
                .OrderByDescending(p => p.UserId == trip.OrganizerId)
                .ThenBy(p => p.User?.Email)
                .Select(p => new SelectListItem
                {
                    Value = p.UserId,
                    Text = p.UserId == trip.OrganizerId
                        ? $"{p.User?.Email ?? p.UserId} (Organizator)"
                        : (p.User?.Email ?? p.UserId)
                })
                .ToList();
        }
    }
}
