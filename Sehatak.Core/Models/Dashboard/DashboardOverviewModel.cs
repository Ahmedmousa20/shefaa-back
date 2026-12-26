namespace Sehatak.Core.Models.Dashboard;

public class DashboardOverviewModel
{
    // ── KPI Cards ──
    public KpiCardModel TodayAppointments { get; set; } = new();
    public KpiCardModel TotalPatients { get; set; } = new();
    public KpiCardModel NewBookings { get; set; } = new();
    public KpiCardModel TodayRevenue { get; set; } = new();

    // ── Charts ──
    public List<BookingTrendPoint> BookingTrend { get; set; } = [];
    public List<AppointmentDistributionPoint> AppointmentDistribution { get; set; } = [];
    public RevenueChartData Revenue { get; set; } = new();

    // ── Today's Schedule ──
    public AppointmentModel? NextAppointment { get; set; }

    // ── Patient Growth ──
    public PatientGrowthModel PatientGrowth { get; set; } = new();

    // ── Pending Confirmation ──
    public int PendingConfirmationCount { get; set; }

    // ── Quick Stats Row ──
    public QuickStatsModel QuickStats { get; set; } = new();

    // ── Today's Appointments Table ──
    public List<AppointmentModel> TodayAppointmentsList { get; set; } = [];
}

public class BookingTrendPoint
{
    public DateTime Date { get; set; }
    public int Count { get; set; }
}

public class AppointmentDistributionPoint
{
    public string Month { get; set; } = string.Empty;
    public int BookingsCount { get; set; }
}

public class RevenueChartData
{
    public decimal Amount { get; set; }
    public decimal Percentage { get; set; }
}

public class PatientGrowthModel
{
    public int NewPatientsThisMonth { get; set; }
    public int TotalPatients { get; set; }
    public decimal FollowUpRatio { get; set; }
    public decimal GrowthPercentage { get; set; }
}

public class QuickStatsModel
{
    public decimal FollowUpRatio { get; set; }
    public decimal OnlineBookingPercentage { get; set; }
    public decimal NoShowPercentage { get; set; }
    public decimal UncollectedToday { get; set; }
    public int RemindersIn24Hours { get; set; }
    public int WhatsAppMessagesThisMonth { get; set; }
}
