using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Sehatak.Core.Enums;
using Sehatak.Core.Models.SharedModels.Response;
using Sehatak.Infrastructure.Persistence;

namespace Sehatak.Api.Middlewares;

/// <summary>
/// Extracts DoctorId from JWT claims and makes it available via HttpContext.Items
/// for controllers and services to use as tenant discriminator.
/// Also stops deactivated doctors, and keeps the platform admin out of the doctors' own endpoints.
/// </summary>
public class TenantResolutionMiddleware
{
    private readonly RequestDelegate _next;

    public TenantResolutionMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, ApplicationDbContext dbContext)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            var metadata = context.GetEndpoint()?.Metadata;
            var isProtected = metadata?.GetMetadata<IAuthorizeData>() != null
                && metadata.GetMetadata<IAllowAnonymous>() == null;

            // The admin's queries aren't limited to one doctor, so only admin endpoints may run them
            if (isProtected && context.User.IsInRole(nameof(UserRole.Admin))
                && !metadata!.GetOrderedMetadata<IAuthorizeData>().Any(a => a.Roles == nameof(UserRole.Admin)))
            {
                await RejectAsync(context, StatusCodes.Status403Forbidden,
                    "AUTH.FORBIDDEN", "This endpoint isn't available to the platform admin.");
                return;
            }

            var doctorIdClaim = context.User.FindFirst("DoctorId")?.Value;
            if (int.TryParse(doctorIdClaim, out var doctorId))
            {
                // A token stays valid for hours, so a deactivated doctor is stopped here
                if (isProtected && !await dbContext.Doctors.IgnoreQueryFilters()
                        .AnyAsync(d => d.Id == doctorId && d.IsActive))
                {
                    await RejectAsync(context, StatusCodes.Status401Unauthorized,
                        "AUTH.ACCOUNT_INACTIVE", "Account is inactive.");
                    return;
                }

                context.Items["DoctorId"] = doctorId;
            }

            var roleClaim = context.User.FindFirst(ClaimTypes.Role)?.Value;
            if (!string.IsNullOrEmpty(roleClaim))
            {
                context.Items["UserRole"] = roleClaim;
            }
        }

        await _next(context);
    }

    private static Task RejectAsync(HttpContext context, int statusCode, string messageKey, string message)
    {
        context.Response.StatusCode = statusCode;
        return context.Response.WriteAsJsonAsync(ApiResponse<object>.Fail(messageKey, message));
    }
}
