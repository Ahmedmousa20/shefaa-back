using Sehatak.Core.Entities;
using Sehatak.Core.Models.Dashboard;

namespace Sehatak.Infrastructure.Repository;

/// <summary>Counts and sums for the overview page, worked out by the database.</summary>
public interface IDashboardRepository
{
    Task<DashboardPatientsModel> GetPatientsAsync(int doctorId, DateOnly monthStart);

    /// <summary>Bookings made this month and last month. The points are left for the methods below.</summary>
    Task<DashboardBookingsModel> GetBookingsAsync(int doctorId, DateOnly monthStart, DateOnly today);

    /// <summary>Bookings by the Cairo day they were made on. Days without bookings are left out.</summary>
    Task<List<DashboardPointModel>> GetBookingsByDayAsync(int doctorId, DateOnly from);

    /// <summary>Bookings by the Cairo month they were made in. Months without bookings are left out.</summary>
    Task<List<DashboardPointModel>> GetBookingsByMonthAsync(int doctorId, DateOnly from);

    /// <summary>Collected fees by month of the appointment. Months without any are left out.</summary>
    Task<List<DashboardPointModel>> GetRevenueByMonthAsync(int doctorId, DateOnly from, DateOnly before);

    Task<(List<Appointment> Nearest, int Count)> GetPendingOnlineAsync(int doctorId, DateOnly from, int take);

    Task<List<DashboardActivityModel>> GetActivityAsync(int doctorId, int take);

    Task<(int RemindersLast24Hours, int SentThisMonth)> GetMessagesAsync(int doctorId, DateOnly monthStart);
}
