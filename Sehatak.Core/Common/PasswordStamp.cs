namespace Sehatak.Core.Common;

public static class PasswordStamp
{
    /// <summary>
    /// The current second. A token's issue time has no fractions, so the token issued
    /// right after a password change must not look older than the change.
    /// </summary>
    public static DateTime Now
    {
        get
        {
            var now = DateTime.UtcNow;
            return now.AddTicks(-(now.Ticks % TimeSpan.TicksPerSecond));
        }
    }
}
