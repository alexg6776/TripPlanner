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
    }
}
