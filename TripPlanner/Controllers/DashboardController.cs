using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TripPlanner.Models;
using TripPlanner.ViewModels;

namespace TripPlanner.Controllers
{
    [Authorize]
    public class DashboardController : Controller
    {
        [HttpGet]
        public IActionResult Index(ActivityStatus? status = null)
        {
            var viewModel = new DashboardViewModel
            {
                UserDisplayName = User.Identity?.Name ?? "Utilizator",
                SelectedStatus = status
            };

            return View(viewModel);
        }
    }
}
