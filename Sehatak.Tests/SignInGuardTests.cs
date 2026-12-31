using Sehatak.Application.Constants;
using Sehatak.Application.Modules.Auth;
using Sehatak.Core.Enums;
using Sehatak.Core.Exceptions;

namespace Sehatak.Tests;

public class SignInGuardTests
{
    [Fact]
    public void Stops_the_eleventh_attempt_however_the_email_is_typed()
    {
        using var guard = new SignInGuard(new LimitOptions());
        for (var i = 0; i < 10; i++) guard.CountAttempt(UserRole.Doctor, "a@example.com");

        var refused = Assert.Throws<CustomException>(() => guard.CountAttempt(UserRole.Doctor, " A@Example.com "));
        Assert.Equal(429, refused.StatusCode);
    }

    [Fact]
    public void Other_accounts_are_not_affected()
    {
        using var guard = new SignInGuard(new LimitOptions());
        for (var i = 0; i < 10; i++) guard.CountAttempt(UserRole.Doctor, "a@example.com");

        guard.CountAttempt(UserRole.Doctor, "b@example.com");
        guard.CountAttempt(UserRole.Assistant, "a@example.com");
    }
}
