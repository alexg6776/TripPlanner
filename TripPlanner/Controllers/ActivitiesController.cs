using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TripPlanner.Authorization;
using TripPlanner.Data;
using TripPlanner.Models;
using TripPlanner.ViewModels;

namespace TripPlanner.Controllers
{
    [Authorize]
    public class ActivitiesController(
        ApplicationDbContext context,
        IAuthorizationService authorizationService) : Controller
    {
        [HttpGet]
        public async Task<IActionResult> Create(int tripId)
        {
            var trip = await context.Trips.FindAsync(tripId);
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
                EndDate = defaultStart.AddHours(2)
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ActivityFormViewModel model)
        {
            var trip = await context.Trips.FindAsync(model.TripId);
            if (trip is null)
            {
                return NotFound();
            }

            var authResult = await authorizationService.AuthorizeAsync(User, trip, AppPolicies.IsTripOrganizer);
            if (!authResult.Succeeded)
            {
                return Forbid();
            }

            if (!ModelState.IsValid)
            {
                model.TripTitle = trip.Title;
                return View(model);
            }

            var activity = new Activity
            {
                TripId = trip.Id,
                Title = model.Title.Trim(),
                Description = model.Description.Trim(),
                Status = model.Status,
                StartDate = model.StartDate,
                EndDate = model.EndDate
            };

            context.Activities.Add(activity);
            await context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Activitatea „{activity.Title}” a fost adăugată.";
            return RedirectToAction("Details", "Trips", new { id = trip.Id });
        }
    }
}
