using Sehatak.Core.Enums;

namespace Sehatak.Core.Models.Dashboard;

/// <summary>Everything the overview page shows. Days and months are Cairo ones.</summary>
public class DashboardOverviewModel
{
    public DashboardTodayModel Today { get; set; } = new();
    public DashboardPatientsModel Patients { get; set; } = new();
    public DashboardBookingsModel Bookings { get; set; } = new();
    public DashboardRevenueModel Revenue { get; set; } = new();

    /// <summary>The next booked time today that hasn't passed.</summary>
    public AppointmentModel? NextAppointment { get; set; }

    /// <summary>Today's appointments that aren't over, in the order of the queue.</summary>
    public List<AppointmentModel> UpcomingToday { get; set; } = [];

    /// <summary>Online bookings that wait for the clinic's approval, the nearest first.</summary>
    public List<AppointmentModel> PendingOnline { get; set; } = [];
    public int PendingOnlineCount { get; set; }

    public List<DashboardActivityModel> Activity { get; set; } = [];

    public int RemindersLast24Hours { get; set; }
    public int WhatsAppMessagesThisMonth { get; set; }
}

public class DashboardTodayModel
{
    public int Total { get; set; }
    public int Completed { get; set; }
    public int Remaining { get; set; }
    /// <summary>Patients who arrived and wait for their turn.</summary>
    public int Waiting { get; set; }
    /// <summary>Money received today, for any work. The same number as the accounts page.</summary>
    public decimal Collected { get; set; }
    /// <summary>What is left to pay for today's appointments and today's other charges.</summary>
    public decimal Uncollected { get; set; }
}

public class DashboardPatientsModel
{
    public int Total { get; set; }
    public int NewThisMonth { get; set; }
    public int NewLastMonth { get; set; }
}

public class DashboardBookingsModel
{
    /// <summary>Bookings made this month, whatever the date of the appointment.</summary>
    public int ThisMonth { get; set; }
    public int LastMonth { get; set; }
    public int OnlineThisMonth { get; set; }
    public int FollowUpsThisMonth { get; set; }

    /// <summary>Appointments of this month up to today.</summary>
    public int CompletedThisMonth { get; set; }
    public int NoShowsThisMonth { get; set; }

    /// <summary>Bookings made on each of the last 14 days, today included.</summary>
    public List<DashboardPointModel> Daily { get; set; } = [];
    /// <summary>Bookings made in each of the last 6 months, this one included.</summary>
    public List<DashboardPointModel> Monthly { get; set; } = [];
}

public class DashboardRevenueModel
{
    public decimal ThisMonth { get; set; }
    public decimal LastMonth { get; set; }
    /// <summary>Money received in each of the last 6 months.</summary>
    public List<DashboardPointModel> Monthly { get; set; } = [];
}

public class DashboardPointModel
{
    /// <summary>The day, or the first day of the month.</summary>
    public DateOnly Date { get; set; }
    public decimal Value { get; set; }
}

public class DashboardActivityModel
{
    public int AppointmentId { get; set; }
    public string? PatientName { get; set; }
    public AppointmentStatus Status { get; set; }
    /// <summary>True for a booking that hasn't changed since it was made.</summary>
    public bool IsNew { get; set; }
    public DateTime Date { get; set; }
}
