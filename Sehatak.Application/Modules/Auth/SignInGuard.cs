using System.Threading.RateLimiting;
using Sehatak.Application.Constants;
using Sehatak.Core.Enums;
using Sehatak.Core.Exceptions;

namespace Sehatak.Application.Modules.Auth;

/// <summary>
/// Limits the sign-in attempts on one account, wherever they come from, because someone who guesses a password can use
/// many addresses. Emails without an account are counted the same way, so the answer doesn't tell which ones exist.
/// Devices that are already signed in stay signed in.
/// </summary>
public sealed class SignInGuard(LimitOptions limits) : IDisposable
{
    private readonly PartitionedRateLimiter<string> _limiter = PartitionedRateLimiter.Create<string, string>(account =>
        RateLimitPartition.GetFixedWindowLimiter(account, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = limits.SignInAttempts,
            Window = TimeSpan.FromMinutes(limits.SignInWindowMinutes)
        }));

    /// <summary>Counts an attempt, or throws when the account had too many.</summary>
    public void CountAttempt(UserRole role, string email)
    {
        using var lease = _limiter.AttemptAcquire($"{role}:{email.Trim().ToLowerInvariant()}");
        if (!lease.IsAcquired)
            throw new CustomException($"Too many attempts on this account. Try again in {limits.SignInWindowMinutes} minutes.", 429, "AUTH.ACCOUNT_LOCKED");
    }

    public void Dispose() => _limiter.Dispose();
}
