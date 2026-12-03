using System.Security.Claims;
using AviorCrewMgt.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;

namespace AviorCrewMgt.Web.Authorization;

internal sealed class SuperAdminRequirement : IAuthorizationRequirement
{
    public const string PolicyName = "SuperAdmin";
}

internal sealed class SuperAdminHandler(
    SuperAdminAccessReader accessReader,
    IHttpContextAccessor httpContextAccessor)
    : AuthorizationHandler<SuperAdminRequirement>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        SuperAdminRequirement requirement)
    {
        var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (context.User.Identity?.IsAuthenticated != true ||
            string.IsNullOrEmpty(userId))
        {
            return;
        }

        var cancellationToken = httpContextAccessor.HttpContext?.RequestAborted
            ?? CancellationToken.None;

        if (await accessReader.IsSuperAdminAsync(userId, cancellationToken))
        {
            context.Succeed(requirement);
        }
    }
}