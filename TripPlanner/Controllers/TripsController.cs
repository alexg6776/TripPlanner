using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TripPlanner.Authorization;
using TripPlanner.Data;
using TripPlanner.Models;
using TripPlanner.Services;
using TripPlanner.ViewModels;

namespace TripPlanner.Controllers
{
    [Authorize]
    public class TripsController(
        ApplicationDbContext context,
        UserManager<IdentityUser> userManager,
        IAuthorizationService authorizationService,
        IFileStorageService fileStorageService) : Controller
    {
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var userId = userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
            {
                return Challenge();
            }

            IQueryable<Trip> query = context.Trips
                .Include(t => t.Organizer)
                .Include(t => t.Participants)
                .Include(t => t.Activities);

            if (!User.IsInRole(AppRoles.Admin))
            {
                query = query.Where(t =>
                    t.OrganizerId == userId ||
                    t.Participants.Any(p => p.UserId == userId));
            }

            var trips = await query
                .OrderBy(t => t.StartDate)
                .ToListAsync();

            ViewBag.CurrentUserId = userId;
            return View(trips);
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var userId = userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
            {
                return Challenge();
            }

            var trip = await context.Trips
                .Include(t => t.Organizer)
                .Include(t => t.Participants)
                    .ThenInclude(p => p.User)
                .Include(t => t.Activities)
                    .ThenInclude(a => a.AssignedUser)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (trip is null)
            {
                return NotFound();
            }

            var isAdmin = User.IsInRole(AppRoles.Admin);
            var isOrganizer = string.Equals(trip.OrganizerId, userId, StringComparison.Ordinal);
            var isParticipant = trip.Participants.Any(p => string.Equals(p.UserId, userId, StringComparison.Ordinal));

            if (!isAdmin && !isOrganizer && !isParticipant)
            {
                return Forbid();
            }

            var authResult = await authorizationService.AuthorizeAsync(User, trip, AppPolicies.IsTripOrganizer);

            var viewModel = new TripDetailsViewModel
            {
                Trip = trip,
                CanManageTrip = authResult.Succeeded,
                IsOrganizer = isOrganizer
            };

            return View(viewModel);
        }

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
            return RedirectToAction(nameof(Details), new { id = trip.Id });
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var (trip, errorResult) = await GetAuthorizedTripAsync(id);
            if (errorResult is not null)
            {
                return errorResult;
            }

            var viewModel = new TripFormViewModel
            {
                Id = trip!.Id,
                Title = trip.Title,
                Destination = trip.Destination,
                Description = trip.Description,
                StartDate = trip.StartDate,
                EndDate = trip.EndDate
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, TripFormViewModel model)
        {
            if (model.Id.HasValue && model.Id.Value != id)
            {
                return BadRequest();
            }

            var (trip, errorResult) = await GetAuthorizedTripAsync(id);
            if (errorResult is not null)
            {
                return errorResult;
            }

            if (!ModelState.IsValid)
            {
                model.Id = id;
                return View(model);
            }

            trip!.Title = model.Title.Trim();
            trip.Destination = model.Destination.Trim();
            trip.Description = model.Description.Trim();
            trip.StartDate = model.StartDate.Date;
            trip.EndDate = model.EndDate.Date;

            await context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Călătoria „{trip.Title}” a fost actualizată.";
            return RedirectToAction(nameof(Details), new { id = trip.Id });
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var (trip, errorResult) = await GetAuthorizedTripAsync(
                id,
                q => q.Include(t => t.Activities).Include(t => t.Participants));

            if (errorResult is not null)
            {
                return errorResult;
            }

            return View(trip);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var (trip, errorResult) = await GetAuthorizedTripAsync(
                id,
                q => q.Include(t => t.Activities).ThenInclude(a => a.MediaItems));

            if (errorResult is not null)
            {
                return errorResult;
            }

            var mediaPaths = trip!.Activities
                .SelectMany(a => a.MediaItems)
                .Select(m => m.UrlOrPath)
                .ToList();

            var title = trip.Title;
            context.Trips.Remove(trip);
            await context.SaveChangesAsync();

            foreach (var path in mediaPaths)
            {
                fileStorageService.DeleteFile(path);
            }

            TempData["SuccessMessage"] = $"Călătoria „{title}” a fost ștearsă.";
            return RedirectToAction(nameof(Index));
        }

        private async Task<(Trip? Trip, IActionResult? ErrorResult)> GetAuthorizedTripAsync(
            int id,
            Func<IQueryable<Trip>, IQueryable<Trip>>? include = null)
        {
            IQueryable<Trip> query = context.Trips;
            if (include is not null)
            {
                query = include(query);
            }

            var trip = await query.FirstOrDefaultAsync(t => t.Id == id);
            if (trip is null)
            {
                return (null, NotFound());
            }

            var authResult = await authorizationService.AuthorizeAsync(User, trip, AppPolicies.IsTripOrganizer);
            if (!authResult.Succeeded)
            {
                return (null, Forbid());
            }

            return (trip, null);
        }
    }
}
