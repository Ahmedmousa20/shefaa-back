using Microsoft.EntityFrameworkCore;
using Sehatak.Core.Common;
using Sehatak.Core.Entities;
using Sehatak.Core.Enums;
using Sehatak.Core.Models.Dashboard;
using Sehatak.Infrastructure.Repository;

namespace Sehatak.Application.Modules.Dashboard;

using Appointment = Sehatak.Core.Entities.Appointment;
using Patient = Sehatak.Core.Entities.Patient;

public class DashboardService : IDashboardService
{
    private readonly IGenericRepository<Appointment> _appointmentRepo;
    private readonly IGenericRepository<Patient> _patientRepo;
    private readonly IGenericRepository<WhatsAppMessage> _whatsappRepo;

    public DashboardService(
        IGenericRepository<Appointment> appointmentRepo,
        IGenericRepository<Patient> patientRepo,
        IGenericRepository<WhatsAppMessage> whatsappRepo)
    {
        _appointmentRepo = appointmentRepo;
        _patientRepo = patientRepo;
        _whatsappRepo = whatsappRepo;
    }

    public async Task<DashboardOverviewModel> GetOverviewAsync(int doctorId)
    {
        var today = ClinicClock.Today;
        var monthStart = ClinicClock.MonthStartUtc;

        // Today's appointments
        var todayAppointments = await _appointmentRepo
            .FindByCondition(a => a.FkDoctorId == doctorId && a.AppointmentDate == today)
            .ToListAsync();

        var examined = todayAppointments.Count(a => a.Status == (int)AppointmentStatus.Completed);
        var remaining = todayAppointments.Count(a =>
            a.Status != (int)AppointmentStatus.Completed &&
            a.Status != (int)AppointmentStatus.Cancelled &&
            a.Status != (int)AppointmentStatus.NoShow);

        // Total patients
        var allPatients = await _patientRepo
            .FindByCondition(p => p.FkDoctorId == doctorId)
            .ToListAsync();

        var newThisMonth = allPatients.Count(p => p.CreationDate >= monthStart);
        var returning = allPatients.Count - newThisMonth;

        // New bookings this month
        var monthBookings = await _appointmentRepo
            .FindByCondition(a => a.FkDoctorId == doctorId && a.CreationDate >= monthStart)
            .ToListAsync();

        var onlineBookings = monthBookings.Count(b => b.BookingSource == (int)BookingSource.Online);
        var phoneWalkinBookings = monthBookings.Count - onlineBookings;

        // Today's revenue
        var collectedToday = todayAppointments
            .Where(a => a.PaymentStatus == (int)PaymentStatus.Paid)
            .Sum(a => a.FeeAmount ?? 0);

        var uncollectedToday = todayAppointments
            .Where(a => a.PaymentStatus == (int)PaymentStatus.Unpaid &&
                        a.Status != (int)AppointmentStatus.Cancelled &&
                        a.Status != (int)AppointmentStatus.NoShow)
            .Sum(a => a.FeeAmount ?? 0);

        // Pending confirmation
        var pendingConfirmation = await _appointmentRepo
            .FindByCondition(a => a.FkDoctorId == doctorId &&
                                  a.Status == (int)AppointmentStatus.Pending &&
                                  a.BookingSource == (int)BookingSource.Online)
            .CountAsync();

        // Quick stats
        var totalAppointments = monthBookings.Count;
        var followupCount = monthBookings.Count(b => b.VisitType == (int)VisitType.FollowUp);
        var followupRatio = totalAppointments > 0 ? (double)followupCount / totalAppointments * 100 : 0;
        var onlineRatio = totalAppointments > 0 ? (double)onlineBookings / totalAppointments * 100 : 0;
        var noShowCount = monthBookings.Count(b => b.Status == (int)AppointmentStatus.NoShow);
        var noShowRatio = totalAppointments > 0 ? (double)noShowCount / totalAppointments * 100 : 0;

        // Reminders in 24h (appointments tomorrow)
        var tomorrow = today.AddDays(1);
        var remindersIn24h = await _appointmentRepo
            .FindByCondition(a => a.FkDoctorId == doctorId &&
                                  a.AppointmentDate == tomorrow &&
                                  a.Status != (int)AppointmentStatus.Cancelled)
            .CountAsync();

        // WhatsApp messages this month
        var whatsappThisMonth = await _whatsappRepo
            .FindByCondition(m => m.FkDoctorId == doctorId && m.SentAt >= monthStart)
            .CountAsync();

        var bookingTrend = await GetBookingTrendAsync(doctorId);

        return new DashboardOverviewModel
        {
            TodayAppointments = new KpiCardModel
            {
                Label = "TodayAppointments",
                Value = todayAppointments.Count.ToString(),
                SubValue1Label = "Examined",
                SubValue1 = examined.ToString(),
                SubValue2Label = "Remaining",
                SubValue2 = remaining.ToString()
            },
            TotalPatients = new KpiCardModel
            {
                Label = "TotalPatients",
                Value = allPatients.Count.ToString(),
                SubValue1Label = "New",
                SubValue1 = newThisMonth.ToString(),
                SubValue2Label = "Returning",
                SubValue2 = returning.ToString()
            },
            NewBookings = new KpiCardModel
            {
                Label = "NewBookings",
                Value = monthBookings.Count.ToString(),
                SubValue1Label = "Online",
                SubValue1 = onlineBookings.ToString(),
                SubValue2Label = "PhoneWalkin",
                SubValue2 = phoneWalkinBookings.ToString()
            },
            TodayRevenue = new KpiCardModel
            {
                Label = "TodayRevenue",
                Value = (collectedToday + uncollectedToday).ToString("0.##"),
                SubValue1Label = "Collected",
                SubValue1 = collectedToday.ToString("0.##"),
                SubValue2Label = "Uncollected",
                SubValue2 = uncollectedToday.ToString("0.##")
            },
            BookingTrend = bookingTrend
                .Select(t => new BookingTrendPoint { Date = t.Date.ToDateTime(TimeOnly.MinValue), Count = t.Count })
                .ToList(),
            PatientGrowth = new PatientGrowthModel
            {
                NewPatientsThisMonth = newThisMonth,
                TotalPatients = allPatients.Count,
                FollowUpRatio = (decimal)Math.Round(followupRatio, 1)
            },
            PendingConfirmationCount = pendingConfirmation,
            QuickStats = new QuickStatsModel
            {
                FollowUpRatio = (decimal)Math.Round(followupRatio, 1),
                OnlineBookingPercentage = (decimal)Math.Round(onlineRatio, 1),
                NoShowPercentage = (decimal)Math.Round(noShowRatio, 1),
                UncollectedToday = uncollectedToday,
                RemindersIn24Hours = remindersIn24h,
                WhatsAppMessagesThisMonth = whatsappThisMonth
            }
        };
    }

    public async Task<IEnumerable<BookingTrendModel>> GetBookingTrendAsync(int doctorId, int days = 14)
    {
        days = Math.Clamp(days, 1, 90);
        var today = ClinicClock.Today;
        var startDate = today.AddDays(1 - days); // today is the last of the days

        var appointments = await _appointmentRepo
            .FindByCondition(a => a.FkDoctorId == doctorId && a.AppointmentDate >= startDate && a.AppointmentDate <= today)
            .ToListAsync();

        var trend = new List<BookingTrendModel>();
        for (var i = 0; i < days; i++)
        {
            var date = startDate.AddDays(i);
            trend.Add(new BookingTrendModel
            {
                Date = date,
                Count = appointments.Count(a => a.AppointmentDate == date)
            });
        }

        return trend;
    }
}
