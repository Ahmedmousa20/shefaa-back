using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Sehatak.Api.Filters;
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

            // Assistants reach only the endpoints opened to them: bookings, the queue and patient files
            var isAssistant = context.User.IsInRole(nameof(UserRole.Assistant));
            if (isProtected && isAssistant && metadata!.GetMetadata<AssistantAllowedAttribute>() == null)
            {
                await RejectAsync(context, StatusCodes.Status403Forbidden,
                    "AUTH.FORBIDDEN", "Only the doctor can do this.");
                return;
            }

            var doctorIdClaim = context.User.FindFirst("DoctorId")?.Value;
            if (int.TryParse(doctorIdClaim, out var doctorId))
            {
                // A token stays valid for hours, so a deactivated doctor is stopped here
                var issuedAt = IssuedAt(context);
                if (isProtected && !await dbContext.Doctors.IgnoreQueryFilters()
                        .AnyAsync(d => d.Id == doctorId && d.IsActive
                            && (isAssistant || d.PasswordChangedAt == null || d.PasswordChangedAt <= issuedAt)))
                {
                    await RejectAsync(context, StatusCodes.Status401Unauthorized,
                        "AUTH.ACCOUNT_INACTIVE", "Account is inactive.");
                    return;
                }

                if (isProtected && isAssistant && !await IsActiveAssistantAsync(context, dbContext, doctorId))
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

    private static async Task<bool> IsActiveAssistantAsync(
        HttpContext context, ApplicationDbContext dbContext, int doctorId) =>
        int.TryParse(context.User.FindFirst("AssistantId")?.Value, out var assistantId)
        && IssuedAt(context) is var issuedAt
        && await dbContext.Assistants.IgnoreQueryFilters()
            .AnyAsync(a => a.Id == assistantId && a.FkDoctorId == doctorId && a.IsActive
                && (a.PasswordChangedAt == null || a.PasswordChangedAt <= issuedAt));

    // A token without the claim is older than this check, so it counts as issued before any password change
    private static DateTime IssuedAt(HttpContext context) =>
        long.TryParse(context.User.FindFirst(JwtRegisteredClaimNames.Iat)?.Value, out var seconds)
            ? DateTimeOffset.FromUnixTimeSeconds(seconds).UtcDateTime
            : DateTime.UnixEpoch;

    private static Task RejectAsync(HttpContext context, int statusCode, string messageKey, string message)
    {
        context.Response.StatusCode = statusCode;
        return context.Response.WriteAsJsonAsync(ApiResponse<object>.Fail(messageKey, message));
    }
}
