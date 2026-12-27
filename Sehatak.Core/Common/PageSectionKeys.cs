namespace Sehatak.Core.Common;

/// <summary>The sections of a public page, in their first order.</summary>
public static class PageSectionKeys
{
    public const string Hero = "hero";
    public const string Booking = "booking";

    public static readonly string[] All =
        [Hero, "services", "video", "clinics", "about", "achievements", "gallery", "reviews", "faq", Booking];

    /// <summary>Patients always need these two, so they can't be hidden.</summary>
    public static bool IsRequired(string key) => key is Hero or Booking;
}
