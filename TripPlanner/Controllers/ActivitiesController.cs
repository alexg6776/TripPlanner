using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TripPlanner.Authorization;
using TripPlanner.Data;
using TripPlanner.Models;
using TripPlanner.Services;
using TripPlanner.ViewModels;

namespace TripPlanner.Controllers
{
    [Authorize]
    public class ActivitiesController(
        ApplicationDbContext context,
        UserManager<IdentityUser> userManager,
        IAuthorizationService authorizationService,
        IFileStorageService fileStorageService,
        IOptions<FileStorageOptions> fileStorageOptions) : Controller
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
                .AsNoTracking()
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
        public async Task<IActionResult> Details(int id)
        {
            var userId = userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
            {
                return Challenge();
            }

            var activity = await context.Activities
                .AsNoTracking()
                .AsSplitQuery()
                .Include(a => a.Trip)
                    .ThenInclude(t => t!.Organizer)
                .Include(a => a.Trip)
                    .ThenInclude(t => t!.Participants)
                .Include(a => a.AssignedUser)
                .Include(a => a.MediaItems)
                .Include(a => a.Comments)
                    .ThenInclude(c => c.User)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (activity is null || activity.Trip is null)
            {
                return NotFound();
            }

            var memberAuthResult = await authorizationService.AuthorizeAsync(User, activity.Trip, AppPolicies.IsTripMember);
            if (!memberAuthResult.Succeeded)
            {
                return Forbid();
            }

            var isOrganizer = string.Equals(activity.Trip.OrganizerId, userId, StringComparison.Ordinal);
            var isParticipant = activity.Trip.Participants.Any(p => string.Equals(p.UserId, userId, StringComparison.Ordinal));
            var organizerAuthResult = await authorizationService.AuthorizeAsync(User, activity.Trip, AppPolicies.IsTripOrganizer);

            var viewModel = new ActivityDetailsViewModel
            {
                Activity = activity,
                CanManageActivity = organizerAuthResult.Succeeded,
                CanComment = isOrganizer || isParticipant,
                MaxImageSizeBytes = fileStorageOptions.Value.MaxImageSizeBytes,
                MaxVideoSizeBytes = fileStorageOptions.Value.MaxVideoSizeBytes
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(104_857_600)]
        [RequestFormLimits(MultipartBodyLengthLimit = 104_857_600)]
        public Task<IActionResult> UploadImage([FromRoute] int id, IFormFile? imageFile) =>
            SaveUploadedMediaAsync(
                id,
                imageFile,
                MediaType.Image,
                "MediaErrorMessage",
                "Nu s-a putut încărca imaginea.",
                "Imaginea a fost încărcată cu succes.");

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(104_857_600)]
        [RequestFormLimits(MultipartBodyLengthLimit = 104_857_600)]
        public Task<IActionResult> UploadVideo([FromRoute] int id, IFormFile? videoFile) =>
            SaveUploadedMediaAsync(
                id,
                videoFile,
                MediaType.VideoUpload,
                "VideoErrorMessage",
                "Nu s-a putut încărca videoclipul.",
                "Videoclipul a fost încărcat cu succes.");

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddVideoEmbed([FromRoute] int id, string? videoUrl)
        {
            var (activity, errorResult) = await GetAuthorizedActivityAsync(
                id,
                q => q.Include(a => a.Trip));

            if (errorResult is not null)
            {
                return errorResult;
            }

            if (!VideoEmbedUrlParser.TryNormalizeEmbedUrl(videoUrl, out var embedUrl, out var errorMessage))
            {
                TempData["EmbedErrorMessage"] = errorMessage ?? "Link video invalid.";
                TempData["EmbedVideoUrl"] = videoUrl;
                return RedirectToAction(nameof(Details), new { id = activity!.Id });
            }

            context.MediaItems.Add(new MediaItem
            {
                ActivityId = activity!.Id,
                MediaType = MediaType.VideoEmbed,
                UrlOrPath = embedUrl!
            });
            await context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Videoclipul extern a fost adăugat cu succes.";
            return RedirectToAction(nameof(Details), new { id = activity.Id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteMedia([FromRoute] int id)
        {
            var mediaItem = await context.MediaItems
                .Include(m => m.Activity)
                    .ThenInclude(a => a!.Trip)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (mediaItem is null || mediaItem.Activity is null || mediaItem.Activity.Trip is null)
            {
                return NotFound();
            }

            var authResult = await authorizationService.AuthorizeAsync(User, mediaItem.Activity.Trip, AppPolicies.IsTripOrganizer);
            if (!authResult.Succeeded)
            {
                return Forbid();
            }

            var activityId = mediaItem.ActivityId;
            var mediaPath = mediaItem.UrlOrPath;
            var isImage = mediaItem.MediaType == MediaType.Image;

            context.MediaItems.Remove(mediaItem);
            await context.SaveChangesAsync();

            fileStorageService.DeleteFile(mediaPath);

            TempData["SuccessMessage"] = isImage
                ? "Imaginea a fost ștearsă."
                : "Videoclipul a fost șters.";

            return RedirectToAction(nameof(Details), new { id = activityId });
        }

        private async Task<IActionResult> SaveUploadedMediaAsync(
            int id,
            IFormFile? file,
            MediaType expectedType,
            string errorTempDataKey,
            string defaultErrorMessage,
            string successMessage)
        {
            var (activity, errorResult) = await GetAuthorizedActivityAsync(
                id,
                q => q.Include(a => a.Trip));

            if (errorResult is not null)
            {
                return errorResult;
            }

            var storageResult = await fileStorageService.SaveFileAsync(file, expectedType);
            if (!storageResult.Succeeded || string.IsNullOrWhiteSpace(storageResult.RelativePath))
            {
                TempData[errorTempDataKey] = storageResult.ErrorMessage ?? defaultErrorMessage;
                return RedirectToAction(nameof(Details), new { id = activity!.Id });
            }

            context.MediaItems.Add(new MediaItem
            {
                ActivityId = activity!.Id,
                MediaType = expectedType,
                UrlOrPath = storageResult.RelativePath
            });

            try
            {
                await context.SaveChangesAsync();
            }
            catch
            {
                fileStorageService.DeleteFile(storageResult.RelativePath);
                TempData[errorTempDataKey] = "Nu s-a putut salva elementul media în baza de date. Încearcă din nou.";
                return RedirectToAction(nameof(Details), new { id = activity.Id });
            }

            TempData["SuccessMessage"] = successMessage;
            return RedirectToAction(nameof(Details), new { id = activity.Id });
        }

        [HttpGet]
        public async Task<IActionResult> Create(int tripId)
        {
            var (trip, errorResult) = await GetAuthorizedTripAsync(tripId, asNoTracking: true);
            if (errorResult is not null || trip is null)
            {
                return errorResult ?? NotFound();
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
            var (trip, errorResult) = await GetAuthorizedTripAsync(model.TripId);
            if (errorResult is not null || trip is null)
            {
                return errorResult ?? NotFound();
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

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var (activity, errorResult) = await GetAuthorizedActivityAsync(
                id,
                q => q.Include(a => a.Trip)
                    .ThenInclude(t => t!.Participants)
                        .ThenInclude(p => p.User),
                asNoTracking: true);

            if (errorResult is not null)
            {
                return errorResult;
            }

            var viewModel = new ActivityFormViewModel
            {
                Id = activity!.Id,
                TripId = activity.TripId,
                TripTitle = activity.Trip!.Title,
                Title = activity.Title,
                Description = activity.Description,
                Status = activity.Status,
                StartDate = activity.StartDate,
                EndDate = activity.EndDate,
                AssignedUserId = activity.AssignedUserId,
                AvailableParticipants = BuildParticipantSelectList(activity.Trip)
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit([FromRoute] int id, ActivityFormViewModel model)
        {
            var (activity, errorResult) = await GetAuthorizedActivityAsync(
                id,
                q => q.Include(a => a.Trip)
                    .ThenInclude(t => t!.Participants)
                        .ThenInclude(p => p.User));

            if (errorResult is not null)
            {
                return errorResult;
            }

            if (id != model.Id)
            {
                return BadRequest();
            }

            var trip = activity!.Trip!;
            model.TripId = trip.Id;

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

            activity.Title = model.Title.Trim();
            activity.Description = model.Description.Trim();
            activity.Status = model.Status;
            activity.StartDate = model.StartDate;
            activity.EndDate = model.EndDate;
            activity.AssignedUserId = assignedUserId;

            await context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Activitatea „{activity.Title}” a fost actualizată.";
            return RedirectToAction("Details", "Trips", new { id = trip.Id }, $"activity-{activity.Id}");
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var (activity, errorResult) = await GetAuthorizedActivityAsync(
                id,
                q => q
                    .AsSplitQuery()
                    .Include(a => a.Trip)
                    .Include(a => a.AssignedUser)
                    .Include(a => a.Comments)
                    .Include(a => a.MediaItems),
                asNoTracking: true);

            if (errorResult is not null)
            {
                return errorResult;
            }

            return View(activity);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var (activity, errorResult) = await GetAuthorizedActivityAsync(
                id,
                q => q
                    .Include(a => a.Trip)
                    .Include(a => a.MediaItems));

            if (errorResult is not null)
            {
                return errorResult;
            }

            var mediaPaths = activity!.MediaItems
                .Select(m => m.UrlOrPath)
                .ToList();

            var tripId = activity.TripId;
            var title = activity.Title;

            context.Activities.Remove(activity);
            await context.SaveChangesAsync();

            foreach (var path in mediaPaths)
            {
                fileStorageService.DeleteFile(path);
            }

            TempData["SuccessMessage"] = $"Activitatea „{title}” a fost ștearsă.";
            return RedirectToAction("Details", "Trips", new { id = tripId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Assign(int activityId, string? assignedUserId)
        {
            var (activity, errorResult) = await GetAuthorizedActivityAsync(
                activityId,
                q => q
                    .Include(a => a.Trip)
                        .ThenInclude(t => t!.Participants)
                            .ThenInclude(p => p.User)
                    .Include(a => a.Trip)
                        .ThenInclude(t => t!.Organizer));

            if (errorResult is not null || activity?.Trip is null)
            {
                return errorResult ?? NotFound();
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

        private async Task<(Trip? Trip, IActionResult? ErrorResult)> GetAuthorizedTripAsync(
            int tripId,
            bool asNoTracking = false)
        {
            IQueryable<Trip> query = context.Trips;
            if (asNoTracking)
            {
                query = query.AsNoTracking();
            }

            var trip = await query
                .Include(t => t.Participants)
                    .ThenInclude(p => p.User)
                .FirstOrDefaultAsync(t => t.Id == tripId);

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

        private async Task<(Activity? Activity, IActionResult? ErrorResult)> GetAuthorizedActivityAsync(
            int id,
            Func<IQueryable<Activity>, IQueryable<Activity>>? include = null,
            bool asNoTracking = false)
        {
            IQueryable<Activity> query = context.Activities;
            if (asNoTracking)
            {
                query = query.AsNoTracking();
            }

            if (include is not null)
            {
                query = include(query);
            }

            var activity = await query.FirstOrDefaultAsync(a => a.Id == id);
            if (activity is null || activity.Trip is null)
            {
                return (null, NotFound());
            }

            var authResult = await authorizationService.AuthorizeAsync(User, activity.Trip, AppPolicies.IsTripOrganizer);
            if (!authResult.Succeeded)
            {
                return (null, Forbid());
            }

            return (activity, null);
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
