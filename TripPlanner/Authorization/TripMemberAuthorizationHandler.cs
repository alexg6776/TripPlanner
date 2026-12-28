using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using TripPlanner.Data;
using TripPlanner.Models;

namespace TripPlanner.Authorization
{
    public class TripMemberAuthorizationHandler
        : AuthorizationHandler<TripMemberRequirement, Trip>
    {
        protected override Task HandleRequirementAsync(
            AuthorizationHandlerContext context,
            TripMemberRequirement requirement,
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
                (string.Equals(resource.OrganizerId, userId, StringComparison.Ordinal) ||
                 resource.Participants.Any(p => string.Equals(p.UserId, userId, StringComparison.Ordinal))))
            {
                context.Succeed(requirement);
            }

            return Task.CompletedTask;
        }
    }
}
