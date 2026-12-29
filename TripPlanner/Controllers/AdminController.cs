using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TripPlanner.Data;
using TripPlanner.Services;
using TripPlanner.ViewModels;

namespace TripPlanner.Controllers
{
    [Authorize(Roles = AppRoles.Admin)]
    public class AdminController(
        ApplicationDbContext context,
        UserManager<IdentityUser> userManager,
        IFileStorageService fileStorageService) : Controller
    {
        [HttpGet]
        public async Task<IActionResult> Users(string? q = null)
        {
            var currentAdminId = userManager.GetUserId(User) ?? string.Empty;
            var trimmedQuery = q?.Trim();

            var users = await userManager.Users
                .AsNoTracking()
                .OrderBy(u => u.Email)
                .ToListAsync();

            var adminRole = await context.Roles
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Name == AppRoles.Admin);

            var userRolesMap = await context.UserRoles
                .AsNoTracking()
                .Join(
                    context.Roles.AsNoTracking(),
                    ur => ur.RoleId,
                    r => r.Id,
                    (ur, r) => new { ur.UserId, RoleName = r.Name ?? string.Empty })
                .GroupBy(x => x.UserId)
                .ToDictionaryAsync(
                    g => g.Key,
                    g => g.Select(x => x.RoleName).Where(n => !string.IsNullOrEmpty(n)).Distinct().ToList());

            var organizedTripCounts = await context.Trips
                .AsNoTracking()
                .GroupBy(t => t.OrganizerId)
                .Select(g => new { UserId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.UserId, x => x.Count);

            var participationCounts = await context.TripParticipants
                .AsNoTracking()
                .GroupBy(tp => tp.UserId)
                .Select(g => new { UserId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.UserId, x => x.Count);

            var commentCounts = await context.Comments
                .AsNoTracking()
                .GroupBy(c => c.UserId)
                .Select(g => new { UserId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.UserId, x => x.Count);

            var now = DateTimeOffset.UtcNow;

            var allItems = users.Select(u =>
            {
                var roles = userRolesMap.TryGetValue(u.Id, out var r) ? r : [];
                var isAdmin = adminRole is not null && roles.Contains(AppRoles.Admin);
                var isLockedOut = u.LockoutEnabled && u.LockoutEnd.HasValue && u.LockoutEnd.Value > now;

                return new AdminUserItemViewModel
                {
                    Id = u.Id,
                    Email = u.Email ?? u.UserName ?? u.Id,
                    IsAdmin = isAdmin,
                    IsLockedOut = isLockedOut,
                    OrganizedTripsCount = organizedTripCounts.GetValueOrDefault(u.Id),
                    ParticipationsCount = participationCounts.GetValueOrDefault(u.Id),
                    CommentsCount = commentCounts.GetValueOrDefault(u.Id),
                    Roles = roles
                };
            }).ToList();

            var filteredItems = string.IsNullOrWhiteSpace(trimmedQuery)
                ? allItems
                : allItems
                    .Where(u => u.Email.Contains(trimmedQuery, StringComparison.OrdinalIgnoreCase))
                    .ToList();

            var viewModel = new AdminUsersViewModel
            {
                CurrentAdminId = currentAdminId,
                SearchQuery = trimmedQuery,
                TotalUsersCount = allItems.Count,
                AdminsCount = allItems.Count(u => u.IsAdmin),
                LockedOutCount = allItems.Count(u => u.IsLockedOut),
                Users = filteredItems
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleAdminRole(string userId)
        {
            var currentAdminId = userManager.GetUserId(User);
            if (string.Equals(userId, currentAdminId, StringComparison.Ordinal))
            {
                TempData["ErrorMessage"] = "Nu îți poți revoca propriile drepturi de administrator.";
                return RedirectToAction(nameof(Users));
            }

            var user = await userManager.FindByIdAsync(userId);
            if (user is null)
            {
                return NotFound();
            }

            var isAdmin = await userManager.IsInRoleAsync(user, AppRoles.Admin);
            if (isAdmin)
            {
                var admins = await userManager.GetUsersInRoleAsync(AppRoles.Admin);
                if (admins.Count <= 1)
                {
                    TempData["ErrorMessage"] = "Trebuie să existe cel puțin un administrator activ în platformă.";
                    return RedirectToAction(nameof(Users));
                }

                await userManager.RemoveFromRoleAsync(user, AppRoles.Admin);
                if (!await userManager.IsInRoleAsync(user, AppRoles.Member))
                {
                    await userManager.AddToRoleAsync(user, AppRoles.Member);
                }

                await userManager.UpdateSecurityStampAsync(user);
                TempData["SuccessMessage"] = $"Drepturile de administrator pentru {user.Email} au fost revocate.";
            }
            else
            {
                await userManager.AddToRoleAsync(user, AppRoles.Admin);
                await userManager.UpdateSecurityStampAsync(user);
                TempData["SuccessMessage"] = $"Utilizatorul {user.Email} a primit drepturi de administrator.";
            }

            return RedirectToAction(nameof(Users));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleAccountStatus(string userId)
        {
            var currentAdminId = userManager.GetUserId(User);
            if (string.Equals(userId, currentAdminId, StringComparison.Ordinal))
            {
                TempData["ErrorMessage"] = "Nu îți poți dezactiva propriul cont.";
                return RedirectToAction(nameof(Users));
            }

            var user = await userManager.FindByIdAsync(userId);
            if (user is null)
            {
                return NotFound();
            }

            var isCurrentlyLockedOut = user.LockoutEnabled
                && user.LockoutEnd.HasValue
                && user.LockoutEnd.Value > DateTimeOffset.UtcNow;

            if (isCurrentlyLockedOut)
            {
                await userManager.SetLockoutEndDateAsync(user, null);
                await userManager.ResetAccessFailedCountAsync(user);
                TempData["SuccessMessage"] = $"Contul {user.Email} a fost activat.";
            }
            else
            {
                await userManager.SetLockoutEnabledAsync(user, true);
                await userManager.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue);
                await userManager.UpdateSecurityStampAsync(user);
                TempData["SuccessMessage"] = $"Drepturile de acces pentru {user.Email} au fost revocate (cont dezactivat).";
            }

            return RedirectToAction(nameof(Users));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteUser(string userId)
        {
            var currentAdminId = userManager.GetUserId(User);
            if (string.Equals(userId, currentAdminId, StringComparison.Ordinal))
            {
                TempData["ErrorMessage"] = "Nu îți poți șterge propriul cont de administrator.";
                return RedirectToAction(nameof(Users));
            }

            var user = await userManager.FindByIdAsync(userId);
            if (user is null)
            {
                return NotFound();
            }

            if (await userManager.IsInRoleAsync(user, AppRoles.Admin))
            {
                var admins = await userManager.GetUsersInRoleAsync(AppRoles.Admin);
                if (admins.Count <= 1)
                {
                    TempData["ErrorMessage"] = "Nu poți șterge ultimul administrator din platformă.";
                    return RedirectToAction(nameof(Users));
                }
            }

            var userEmail = user.Email ?? user.UserName ?? user.Id;

            var organizedTrips = await context.Trips
                .Include(t => t.Activities)
                    .ThenInclude(a => a.MediaItems)
                .Where(t => t.OrganizerId == user.Id)
                .ToListAsync();

            var mediaPaths = organizedTrips
                .SelectMany(t => t.Activities)
                .SelectMany(a => a.MediaItems)
                .Select(m => m.UrlOrPath)
                .ToList();

            if (organizedTrips.Count > 0)
            {
                context.Trips.RemoveRange(organizedTrips);
            }

            var participations = await context.TripParticipants
                .Where(tp => tp.UserId == user.Id)
                .ToListAsync();
            if (participations.Count > 0)
            {
                context.TripParticipants.RemoveRange(participations);
            }

            var comments = await context.Comments
                .Where(c => c.UserId == user.Id)
                .ToListAsync();
            if (comments.Count > 0)
            {
                context.Comments.RemoveRange(comments);
            }

            var assignedActivities = await context.Activities
                .Where(a => a.AssignedUserId == user.Id)
                .ToListAsync();
            foreach (var activity in assignedActivities)
            {
                activity.AssignedUserId = null;
            }

            await context.SaveChangesAsync();

            var deleteResult = await userManager.DeleteAsync(user);
            if (!deleteResult.Succeeded)
            {
                var errors = string.Join("; ", deleteResult.Errors.Select(e => e.Description));
                TempData["ErrorMessage"] = $"Nu s-a putut șterge utilizatorul {userEmail}: {errors}";
                return RedirectToAction(nameof(Users));
            }

            foreach (var path in mediaPaths)
            {
                fileStorageService.DeleteFile(path);
            }

            TempData["SuccessMessage"] = $"Utilizatorul {userEmail} și resursele asociate au fost șterse.";
            return RedirectToAction(nameof(Users));
        }
    }
}
