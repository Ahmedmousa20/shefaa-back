using System.Net;
using System.Net.Sockets;
using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Sehatak.Application.Constants;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Api.Filters;

public static class RateLimitPolicies
{
    /// <summary>Sign-in, sign-up and token renewal: slows down password guessing.</summary>
    public const string Auth = "auth";

    /// <summary>Bookings from the public page: slows down filling a clinic's calendar.</summary>
    public const string PublicBooking = "public-booking";

    /// <summary>Public lookups such as free slots and link availability.</summary>
    public const string PublicRead = "public-read";

    /// <summary>Uploaded files, counted per clinic and day, so that one account can't fill the storage.</summary>
    public const string Upload = "upload";

    public static void AddPolicies(RateLimiterOptions options, LimitOptions limits)
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.OnRejected = async (context, cancellationToken) =>
        {
            // Only the uploads are counted over more than a minute
            var isDaily = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var wait) && wait > TimeSpan.FromMinutes(1);
            await context.HttpContext.Response.WriteAsJsonAsync(isDaily
                ? ApiResponse<object>.Fail("FILE.DAILY_LIMIT", "The clinic uploaded too many files today. Try again tomorrow.")
                : ApiResponse<object>.Fail("AUTH.TOO_MANY_ATTEMPTS", "Too many attempts. Try again in a minute."), cancellationToken);
        };

        // Every endpoint, on top of its own policy. Far above what one person's screens ask for.
        options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
            Window(UserOf(context.User) ?? AddressOf(context), limits.RequestsPerMinute, TimeSpan.FromMinutes(1)));

        AddPerMinute(options, Auth, limits.SignInRequestsPerMinute);
        AddPerMinute(options, PublicBooking, limits.BookingRequestsPerMinute);
        AddPerMinute(options, PublicRead, limits.PublicPageRequestsPerMinute);
        options.AddPolicy(Upload, context =>
            Window(context.User.FindFirstValue("DoctorId") ?? AddressOf(context), limits.UploadsPerDay, TimeSpan.FromDays(1)));
    }

    // Counted per address and endpoint, so signing up doesn't use up the sign-in attempts
    private static void AddPerMinute(RateLimiterOptions options, string policy, int permits) =>
        options.AddPolicy(policy, context =>
            Window($"{AddressOf(context)}|{context.GetEndpoint()?.DisplayName}", permits, TimeSpan.FromMinutes(1)));

    private static RateLimitPartition<string> Window(string key, int permits, TimeSpan window) =>
        RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions { PermitLimit = permits, Window = window });

    private static string? UserOf(ClaimsPrincipal user) => user.Identity?.IsAuthenticated == true
        ? $"user:{user.FindFirstValue("DoctorId")}:{user.FindFirstValue("AssistantId")}"
        : null;

    // An IPv6 connection gets billions of addresses that share the first 64 bits, so those count as one
    private static string AddressOf(HttpContext context)
    {
        var address = context.Connection.RemoteIpAddress;
        if (address is not { AddressFamily: AddressFamily.InterNetworkV6, IsIPv4MappedToIPv6: false })
            return address?.MapToIPv4().ToString() ?? "unknown";
        return new IPAddress([.. address.GetAddressBytes().Take(8), .. new byte[8]]).ToString();
    }
}
