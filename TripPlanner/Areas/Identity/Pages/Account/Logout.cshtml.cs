using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace TripPlanner.Areas.Identity.Pages.Account
{
    public class LogoutModel(
        SignInManager<IdentityUser> signInManager,
        ILogger<LogoutModel> logger) : PageModel
    {
        public async Task<IActionResult> OnPost(string? returnUrl = null)
        {
            await signInManager.SignOutAsync();
            logger.LogInformation("Utilizator deconectat.");

            if (returnUrl is not null && Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }

            return RedirectToPage();
        }
    }
}
