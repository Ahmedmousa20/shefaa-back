using Microsoft.Extensions.Configuration;

namespace Sehatak.Application.Constants;

/// <summary>
/// The "Limits" section of the configuration. A number that is left out keeps the value written here.
/// The API reads the section when it starts.
/// </summary>
public class LimitOptions
{
    /// <summary>Uploaded files, for each clinic.</summary>
    public int UploadsPerDay { get; set; } = 300;

    /// <summary>Coming bookings that one mobile can have from the public page of a clinic. Enough for a family that shares it.</summary>
    public int OnlineBookingsPerMobile { get; set; } = 5;

    /// <summary>Sign-in attempts on one account within SignInWindowMinutes, from any address.</summary>
    public int SignInAttempts { get; set; } = 10;
    public int SignInWindowMinutes { get; set; } = 15;

    /// <summary>How long a device stays signed in without being used.</summary>
    public int StaySignedInDays { get; set; } = 30;

    /// <summary>Requests of one user, or of one address without a user, to all endpoints together.</summary>
    public int RequestsPerMinute { get; set; } = 600;

    /// <summary>Requests of one address to each endpoint of sign-in, of online booking, and of the public pages.</summary>
    public int SignInRequestsPerMinute { get; set; } = 10;
    public int BookingRequestsPerMinute { get; set; } = 10;
    public int PublicPageRequestsPerMinute { get; set; } = 120;

    public static LimitOptions From(IConfiguration configuration)
    {
        var limits = configuration.GetSection("Limits").Get<LimitOptions>() ?? new LimitOptions();
        foreach (var limit in typeof(LimitOptions).GetProperties())
        {
            if ((int)limit.GetValue(limits)! < 1)
                throw new InvalidOperationException($"Limits:{limit.Name} must be 1 or more.");
        }
        return limits;
    }
}
