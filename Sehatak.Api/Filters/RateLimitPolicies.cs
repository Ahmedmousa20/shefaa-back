using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace Sehatak.Api.Filters;

public static class RateLimitPolicies
{
    /// <summary>Sign-in, sign-up and token renewal: slows down password guessing.</summary>
    public const string Auth = "auth";

    /// <summary>Bookings from the public page: slows down filling a clinic's calendar.</summary>
    public const string PublicBooking = "public-booking";

    /// <summary>Public lookups such as free slots and link availability.</summary>
    public const string PublicRead = "public-read";

    public static void AddPolicies(RateLimiterOptions options)
    {
        AddPerMinute(options, Auth, 10);
        AddPerMinute(options, PublicBooking, 10);
        AddPerMinute(options, PublicRead, 120);
    }

    // Counted per address and endpoint, so signing up doesn't use up the sign-in attempts
    private static void AddPerMinute(RateLimiterOptions options, string policy, int permits) =>
        options.AddPolicy(policy, context => RateLimitPartition.GetFixedWindowLimiter(
            $"{context.Connection.RemoteIpAddress}|{context.GetEndpoint()?.DisplayName}",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = permits, Window = TimeSpan.FromMinutes(1) }));
}
