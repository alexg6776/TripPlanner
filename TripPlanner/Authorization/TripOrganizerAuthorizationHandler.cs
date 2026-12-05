using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using TripPlanner.Data;
using TripPlanner.Models;

namespace TripPlanner.Authorization
{
    public class TripOrganizerAuthorizationHandler
        : AuthorizationHandler<TripOrganizerRequirement, Trip>
    {
        protected override Task HandleRequirementAsync(
            AuthorizationHandlerContext context,
            TripOrganizerRequirement requirement,
            Trip resource)
        {
            if (context.User.Identity?.IsAuthenticated != true)
            {
                return Task.CompletedTask;
            }

            if (context.User.IsInRole(AppRoles.Admin))
            {
                context.Succeed(requirement);
                return Task.CompletedTask;
            }

            var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!string.IsNullOrEmpty(userId) &&
                string.Equals(resource.OrganizerId, userId, StringComparison.Ordinal))
            {
                context.Succeed(requirement);
            }

            return Task.CompletedTask;
        }
    }
}
