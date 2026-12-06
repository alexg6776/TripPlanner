using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TripPlanner.Data;
using TripPlanner.Models;
using TripPlanner.ViewModels;

namespace TripPlanner.Controllers
{
    [Authorize]
    public class TripsController(
        ApplicationDbContext context,
        UserManager<IdentityUser> userManager) : Controller
    {
        [HttpGet]
        public IActionResult Create()
        {
            return View(new TripFormViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(TripFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var userId = userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
            {
                return Challenge();
            }

            var trip = new Trip
            {
                Title = model.Title.Trim(),
                Destination = model.Destination.Trim(),
                Description = model.Description.Trim(),
                StartDate = model.StartDate.Date,
                EndDate = model.EndDate.Date,
                OrganizerId = userId
            };

            trip.Participants.Add(new TripParticipant
            {
                UserId = userId,
                JoinedAt = DateTime.UtcNow
            });

            context.Trips.Add(trip);
            await context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Călătoria „{trip.Title}” a fost creată cu succes!";
            return RedirectToAction("Index", "Home");
        }
    }
}
