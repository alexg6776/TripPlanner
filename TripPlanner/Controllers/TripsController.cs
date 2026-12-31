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
        IFileStorageService fileStorageService,
        IAiTripSummaryService aiTripSummaryService) : Controller
    {
        [HttpGet]
        public async Task<IActionResult> Index(int page = 1)
        {
            var userId = userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
            {
                return Challenge();
            }

            IQueryable<Trip> query = context.Trips.AsNoTracking();

            if (!User.IsInRole(AppRoles.Admin))
            {
                query = query.Where(t =>
                    t.OrganizerId == userId ||
                    t.Participants.Any(p => p.UserId == userId));
            }

            var totalCount = await query.CountAsync();
            var totalPages = totalCount == 0
                ? 1
                : (int)Math.Ceiling(totalCount / (double)TripIndexViewModel.DefaultPageSize);
            var currentPage = Math.Clamp(page, 1, totalPages);

            var trips = await query
                .OrderBy(t => t.StartDate)
                .ThenBy(t => t.Id)
                .Skip((currentPage - 1) * TripIndexViewModel.DefaultPageSize)
                .Take(TripIndexViewModel.DefaultPageSize)
                .Select(t => new TripListItemViewModel
                {
                    Id = t.Id,
                    Title = t.Title,
                    Destination = t.Destination,
                    Description = t.Description,
                    StartDate = t.StartDate,
                    EndDate = t.EndDate,
                    OrganizerId = t.OrganizerId,
                    ParticipantsCount = t.Participants.Count,
                    ActivitiesCount = t.Activities.Count
                })
                .ToListAsync();

            var viewModel = new TripIndexViewModel
            {
                Trips = trips,
                CurrentUserId = userId,
                CurrentPage = currentPage,
                PageSize = TripIndexViewModel.DefaultPageSize,
                TotalCount = totalCount
            };

            return View(viewModel);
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
                .AsNoTracking()
                .AsSplitQuery()
                .Include(t => t.Organizer)
                .Include(t => t.Participants)
                    .ThenInclude(p => p.User)
                .Include(t => t.Activities)
                    .ThenInclude(a => a.AssignedUser)
                .Include(t => t.Activities)
                    .ThenInclude(a => a.MediaItems)
                .Include(t => t.Activities)
                    .ThenInclude(a => a.Comments)
                        .ThenInclude(c => c.User)
                .Include(t => t.AiSummaries)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (trip is null)
            {
                return NotFound();
            }

            var memberAuthResult = await authorizationService.AuthorizeAsync(User, trip, AppPolicies.IsTripMember);
            if (!memberAuthResult.Succeeded)
            {
                return Forbid();
            }

            var isOrganizer = string.Equals(trip.OrganizerId, userId, StringComparison.Ordinal);
            var isParticipant = trip.Participants.Any(p => string.Equals(p.UserId, userId, StringComparison.Ordinal));
            var organizerAuthResult = await authorizationService.AuthorizeAsync(User, trip, AppPolicies.IsTripOrganizer);

            var latestSummary = trip.AiSummaries
                .OrderByDescending(s => s.GeneratedAt)
                .ThenByDescending(s => s.Id)
                .FirstOrDefault();

            var viewModel = new TripDetailsViewModel
            {
                Trip = trip,
                CanManageTrip = organizerAuthResult.Succeeded,
                IsOrganizer = isOrganizer,
                CanComment = isOrganizer || isParticipant,
                CurrentUserId = userId,
                LatestAiSummary = latestSummary,
                AiSummariesCount = trip.AiSummaries.Count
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
            var (trip, errorResult) = await GetAuthorizedTripAsync(id, asNoTracking: true);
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
        public async Task<IActionResult> Edit([FromRoute] int id, TripFormViewModel model)
        {
            var (trip, errorResult) = await GetAuthorizedTripAsync(id);
            if (errorResult is not null)
            {
                return errorResult;
            }

            if (model.Id.HasValue && model.Id.Value != id)
            {
                return BadRequest();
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
                q => q.AsSplitQuery().Include(t => t.Activities).Include(t => t.Participants),
                asNoTracking: true);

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

        [HttpGet]
        public async Task<IActionResult> AddParticipant(int id, string? searchTerm = null)
        {
            var (trip, errorResult) = await GetAuthorizedTripAsync(
                id,
                q => q.Include(t => t.Participants),
                asNoTracking: true);

            if (errorResult is not null)
            {
                return errorResult;
            }

            var isSearchSubmitted = Request.Query.ContainsKey(nameof(AddParticipantViewModel.SearchTerm));
            var trimmedTerm = searchTerm?.Trim();
            var hasValidSearch = !string.IsNullOrWhiteSpace(trimmedTerm) && trimmedTerm.Length <= 100;

            if (isSearchSubmitted)
            {
                if (string.IsNullOrWhiteSpace(trimmedTerm))
                {
                    ModelState.AddModelError(
                        nameof(AddParticipantViewModel.SearchTerm),
                        "Introdu cel puțin un caracter pentru căutare.");
                }
                else if (trimmedTerm.Length > 100)
                {
                    ModelState.AddModelError(
                        nameof(AddParticipantViewModel.SearchTerm),
                        "Termenul de căutare nu poate depăși 100 de caractere.");
                }
            }

            var viewModel = new AddParticipantViewModel
            {
                TripId = trip!.Id,
                TripTitle = trip.Title,
                SearchTerm = trimmedTerm,
                HasSearched = hasValidSearch
            };

            if (viewModel.HasSearched)
            {
                var normalized = trimmedTerm!.ToLower();
                var existingUserIds = trip.Participants
                    .Select(p => p.UserId)
                    .ToHashSet(StringComparer.Ordinal);

                var matchedUsers = await context.Users
                    .AsNoTracking()
                    .Where(u =>
                        (u.Email != null && u.Email.ToLower().Contains(normalized)) ||
                        (u.UserName != null && u.UserName.ToLower().Contains(normalized)))
                    .OrderBy(u => u.Email ?? u.UserName)
                    .Take(20)
                    .Select(u => new
                    {
                        u.Id,
                        Email = u.Email ?? string.Empty,
                        UserName = u.UserName ?? string.Empty
                    })
                    .ToListAsync();

                viewModel.Results = matchedUsers
                    .Select(u => new ParticipantCandidateViewModel
                    {
                        UserId = u.Id,
                        Email = u.Email,
                        UserName = u.UserName,
                        IsOrganizer = string.Equals(u.Id, trip.OrganizerId, StringComparison.Ordinal),
                        IsAlreadyParticipant = existingUserIds.Contains(u.Id)
                    })
                    .ToList();
            }

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddParticipant(int id, string userId, string? searchTerm = null)
        {
            var (trip, errorResult) = await GetAuthorizedTripAsync(
                id,
                q => q.Include(t => t.Participants));

            if (errorResult is not null)
            {
                return errorResult;
            }

            if (string.IsNullOrWhiteSpace(userId))
            {
                TempData["ErrorMessage"] = "Utilizatorul selectat este invalid.";
                return RedirectToAction(nameof(AddParticipant), new { id, searchTerm });
            }

            var targetUser = await userManager.FindByIdAsync(userId);
            if (targetUser is null)
            {
                TempData["ErrorMessage"] = "Utilizatorul nu a fost găsit.";
                return RedirectToAction(nameof(AddParticipant), new { id, searchTerm });
            }

            var alreadyExists = string.Equals(trip!.OrganizerId, targetUser.Id, StringComparison.Ordinal)
                || trip.Participants.Any(p => string.Equals(p.UserId, targetUser.Id, StringComparison.Ordinal));

            if (alreadyExists)
            {
                TempData["ErrorMessage"] = $"Utilizatorul {targetUser.Email ?? targetUser.UserName} face deja parte din această călătorie.";
                return RedirectToAction(nameof(AddParticipant), new { id, searchTerm });
            }

            context.TripParticipants.Add(new TripParticipant
            {
                TripId = trip.Id,
                UserId = targetUser.Id,
                JoinedAt = DateTime.UtcNow
            });
            await context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Utilizatorul {targetUser.Email ?? targetUser.UserName} a fost adăugat în călătorie.";
            return RedirectToAction(nameof(Details), new { id = trip.Id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveParticipant(int id, string userId)
        {
            var (trip, errorResult) = await GetAuthorizedTripAsync(
                id,
                q => q
                    .Include(t => t.Participants)
                        .ThenInclude(p => p.User)
                    .Include(t => t.Activities));

            if (errorResult is not null)
            {
                return errorResult;
            }

            if (string.IsNullOrWhiteSpace(userId))
            {
                TempData["ErrorMessage"] = "Participant invalid.";
                return RedirectToAction(nameof(Details), new { id = trip!.Id });
            }

            if (string.Equals(userId, trip!.OrganizerId, StringComparison.Ordinal))
            {
                TempData["ErrorMessage"] = "Organizatorul călătoriei nu poate fi eliminat din lista de participanți.";
                return RedirectToAction(nameof(Details), new { id = trip.Id });
            }

            var participant = trip.Participants.FirstOrDefault(
                p => string.Equals(p.UserId, userId, StringComparison.Ordinal));

            if (participant is null)
            {
                TempData["ErrorMessage"] = "Utilizatorul nu face parte din această călătorie.";
                return RedirectToAction(nameof(Details), new { id = trip.Id });
            }

            foreach (var activity in trip.Activities.Where(a => string.Equals(a.AssignedUserId, userId, StringComparison.Ordinal)))
            {
                activity.AssignedUserId = null;
            }

            var displayName = participant.User?.Email ?? participant.User?.UserName ?? "selectat";
            context.TripParticipants.Remove(participant);
            await context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Participantul {displayName} a fost eliminat din călătorie.";
            return RedirectToAction(nameof(Details), new { id = trip.Id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RefreshAiSummary(int id)
        {
            var userId = userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
            {
                return Challenge();
            }

            var trip = await context.Trips
                .AsNoTracking()
                .AsSplitQuery()
                .Include(t => t.Participants)
                .Include(t => t.Activities)
                    .ThenInclude(a => a.AssignedUser)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (trip is null)
            {
                return NotFound();
            }

            if (!string.Equals(trip.OrganizerId, userId, StringComparison.Ordinal))
            {
                return Forbid();
            }

            var aiResult = await aiTripSummaryService.GenerateSummaryAsync(trip, HttpContext.RequestAborted);
            if (!aiResult.Succeeded)
            {
                TempData["AiSummaryErrorMessage"] = aiResult.ErrorMessage ?? "Nu s-a putut genera rezumatul AI.";
                return RedirectToAction(nameof(Details), "Trips", new { id = trip.Id }, "ai-summary");
            }

            var summaryContent = string.IsNullOrWhiteSpace(aiResult.Content)
                ? "Nu există actualizări recente pentru această călătorie."
                : aiResult.Content.Trim();

            context.AiTripSummaries.Add(new AiTripSummary
            {
                TripId = trip.Id,
                Content = summaryContent,
                GeneratedAt = DateTime.UtcNow
            });
            await context.SaveChangesAsync();

            TempData["SuccessMessage"] = aiResult.IsNoActivity
                ? "Nu există actualizări recente pentru această călătorie."
                : "Rezumatul AI al călătoriei a fost actualizat și salvat.";

            return RedirectToAction(nameof(Details), "Trips", new { id = trip.Id }, "ai-summary");
        }

        private async Task<(Trip? Trip, IActionResult? ErrorResult)> GetAuthorizedTripAsync(
            int id,
            Func<IQueryable<Trip>, IQueryable<Trip>>? include = null,
            bool asNoTracking = false)
        {
            IQueryable<Trip> query = context.Trips;
            if (asNoTracking)
            {
                query = query.AsNoTracking();
            }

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
