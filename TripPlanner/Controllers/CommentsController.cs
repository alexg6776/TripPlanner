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
    public class CommentsController(
        ApplicationDbContext context,
        UserManager<IdentityUser> userManager) : Controller
    {
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AddCommentViewModel model)
        {
            var userId = userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
            {
                return Challenge();
            }

            var activity = await context.Activities
                .AsNoTracking()
                .Include(a => a.Trip)
                    .ThenInclude(t => t!.Participants)
                .FirstOrDefaultAsync(a => a.Id == model.ActivityId);

            if (activity is null || activity.Trip is null)
            {
                return NotFound();
            }

            var isOrganizer = string.Equals(activity.Trip.OrganizerId, userId, StringComparison.Ordinal);
            var isParticipant = activity.Trip.Participants.Any(p => string.Equals(p.UserId, userId, StringComparison.Ordinal));

            if (!isOrganizer && !isParticipant)
            {
                return Forbid();
            }

            var trimmedContent = model.Content?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(trimmedContent))
            {
                TempData["CommentErrorActivityId"] = activity.Id;
                TempData["CommentErrorMessage"] = "Comentariul nu poate fi gol.";
                return RedirectToAction("Details", "Trips", new { id = activity.TripId }, $"activity-{activity.Id}");
            }

            if (trimmedContent.Length > 2000)
            {
                TempData["CommentErrorActivityId"] = activity.Id;
                TempData["CommentErrorMessage"] = "Comentariul nu poate depăși 2000 de caractere.";
                return RedirectToAction("Details", "Trips", new { id = activity.TripId }, $"activity-{activity.Id}");
            }

            var comment = new Comment
            {
                ActivityId = activity.Id,
                UserId = userId,
                Content = trimmedContent,
                CreatedAt = DateTime.UtcNow
            };

            context.Comments.Add(comment);
            await context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Comentariul a fost adăugat.";
            return RedirectToAction("Details", "Trips", new { id = activity.TripId }, $"activity-{activity.Id}");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(EditCommentViewModel model)
        {
            var userId = userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
            {
                return Challenge();
            }

            var comment = await context.Comments
                .Include(c => c.Activity)
                .FirstOrDefaultAsync(c => c.Id == model.Id);

            if (comment is null || comment.Activity is null)
            {
                return NotFound();
            }

            if (!string.Equals(comment.UserId, userId, StringComparison.Ordinal))
            {
                return Forbid();
            }

            var trimmedContent = model.Content?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(trimmedContent))
            {
                TempData["EditCommentErrorId"] = comment.Id;
                TempData["EditCommentErrorMessage"] = "Comentariul nu poate fi gol.";
                return RedirectToAction("Details", "Trips", new { id = comment.Activity.TripId }, $"comment-{comment.Id}");
            }

            if (trimmedContent.Length > 2000)
            {
                TempData["EditCommentErrorId"] = comment.Id;
                TempData["EditCommentErrorMessage"] = "Comentariul nu poate depăși 2000 de caractere.";
                return RedirectToAction("Details", "Trips", new { id = comment.Activity.TripId }, $"comment-{comment.Id}");
            }

            comment.Content = trimmedContent;
            await context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Comentariul a fost actualizat.";
            return RedirectToAction("Details", "Trips", new { id = comment.Activity.TripId }, $"comment-{comment.Id}");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id, string? returnUrl = null)
        {
            var userId = userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
            {
                return Challenge();
            }

            var comment = await context.Comments
                .Include(c => c.Activity)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (comment is null || comment.Activity is null)
            {
                return NotFound();
            }

            var isOwner = string.Equals(comment.UserId, userId, StringComparison.Ordinal);
            var isAdmin = User.IsInRole(AppRoles.Admin);

            if (!isOwner && !isAdmin)
            {
                return Forbid();
            }

            var tripId = comment.Activity.TripId;
            var activityId = comment.ActivityId;

            context.Comments.Remove(comment);
            await context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Comentariul a fost șters.";

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }

            return RedirectToAction("Details", "Trips", new { id = tripId }, $"activity-{activityId}");
        }
    }
}
