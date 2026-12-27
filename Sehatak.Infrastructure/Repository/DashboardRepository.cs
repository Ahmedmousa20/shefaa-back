using Microsoft.EntityFrameworkCore;
using Sehatak.Core.Common;
using Sehatak.Core.Entities;
using Sehatak.Core.Enums;
using Sehatak.Core.Models.Dashboard;
using Sehatak.Infrastructure.Persistence;

namespace Sehatak.Infrastructure.Repository;

public class DashboardRepository(ApplicationDbContext context) : IDashboardRepository
{
    private const string Cairo = ClinicClock.TimeZoneId;

    public async Task<DashboardPatientsModel> GetPatientsAsync(int doctorId, DateOnly monthStart)
    {
        var thisMonth = ClinicClock.StartUtc(monthStart);
        var lastMonth = ClinicClock.StartUtc(monthStart.AddMonths(-1));

        return await context.Set<Patient>()
            .Where(p => p.FkDoctorId == doctorId)
            .GroupBy(p => 1)
            .Select(g => new DashboardPatientsModel
            {
                Total = g.Count(),
                NewThisMonth = g.Count(p => p.CreationDate >= thisMonth),
                NewLastMonth = g.Count(p => p.CreationDate >= lastMonth && p.CreationDate < thisMonth)
            })
            .FirstOrDefaultAsync() ?? new DashboardPatientsModel();
    }

    public async Task<DashboardBookingsModel> GetBookingsAsync(int doctorId, DateOnly monthStart, DateOnly today)
    {
        var thisMonth = ClinicClock.StartUtc(monthStart);
        var lastMonth = ClinicClock.StartUtc(monthStart.AddMonths(-1));

        return await Appointments(doctorId)
            .Where(a => a.CreationDate >= lastMonth || a.AppointmentDate >= monthStart)
            .GroupBy(a => 1)
            .Select(g => new DashboardBookingsModel
            {
                ThisMonth = g.Count(a => a.CreationDate >= thisMonth),
                LastMonth = g.Count(a => a.CreationDate >= lastMonth && a.CreationDate < thisMonth),
                OnlineThisMonth = g.Count(a => a.CreationDate >= thisMonth
                    && a.BookingSource == (int)BookingSource.Online),
                FollowUpsThisMonth = g.Count(a => a.CreationDate >= thisMonth
                    && a.VisitType == (int)VisitType.FollowUp),
                CompletedThisMonth = g.Count(a => a.AppointmentDate >= monthStart && a.AppointmentDate <= today
                    && a.Status == (int)AppointmentStatus.Completed),
                NoShowsThisMonth = g.Count(a => a.AppointmentDate >= monthStart && a.AppointmentDate <= today
                    && a.Status == (int)AppointmentStatus.NoShow)
            })
            .FirstOrDefaultAsync() ?? new DashboardBookingsModel();
    }

    public async Task<List<DashboardPointModel>> GetBookingsByDayAsync(int doctorId, DateOnly from)
    {
        var start = ClinicClock.StartUtc(from);
        var days = await Appointments(doctorId)
            .Where(a => a.CreationDate >= start)
            .GroupBy(a => TimeZoneInfo.ConvertTimeBySystemTimeZoneId(a.CreationDate, Cairo).Date)
            .Select(g => new { Day = g.Key, Count = g.Count() })
            .ToListAsync();

        return days.Select(d => new DashboardPointModel { Date = DateOnly.FromDateTime(d.Day), Value = d.Count }).ToList();
    }

    public async Task<List<DashboardPointModel>> GetBookingsByMonthAsync(int doctorId, DateOnly from)
    {
        var start = ClinicClock.StartUtc(from);
        var months = await Appointments(doctorId)
            .Where(a => a.CreationDate >= start)
            .Select(a => TimeZoneInfo.ConvertTimeBySystemTimeZoneId(a.CreationDate, Cairo))
            .GroupBy(date => new { date.Year, date.Month })
            .Select(g => new { g.Key.Year, g.Key.Month, Count = g.Count() })
            .ToListAsync();

        return months.Select(m => new DashboardPointModel { Date = new DateOnly(m.Year, m.Month, 1), Value = m.Count }).ToList();
    }

    public async Task<List<DashboardPointModel>> GetRevenueByMonthAsync(int doctorId, DateOnly from, DateOnly before)
    {
        var months = await Appointments(doctorId)
            .Where(a => a.AppointmentDate >= from && a.AppointmentDate < before
                && a.PaymentStatus == (int)PaymentStatus.Paid)
            .GroupBy(a => new { a.AppointmentDate.Year, a.AppointmentDate.Month })
            .Select(g => new { g.Key.Year, g.Key.Month, Amount = g.Sum(a => a.FeeAmount ?? 0) })
            .ToListAsync();

        return months.Select(m => new DashboardPointModel { Date = new DateOnly(m.Year, m.Month, 1), Value = m.Amount }).ToList();
    }

    public async Task<(List<Appointment> Nearest, int Count)> GetPendingOnlineAsync(int doctorId, DateOnly from, int take)
    {
        var pending = Appointments(doctorId).Where(a => a.Status == (int)AppointmentStatus.Pending
            && a.BookingSource == (int)BookingSource.Online && a.AppointmentDate >= from);

        var nearest = await pending
            .Include(a => a.Patient)
            .Include(a => a.Branch)
            .OrderBy(a => a.AppointmentDate).ThenBy(a => a.TimeSlot).ThenBy(a => a.Id)
            .Take(take)
            .ToListAsync();

        return (nearest, await pending.CountAsync());
    }

    public Task<List<DashboardActivityModel>> GetActivityAsync(int doctorId, int take) =>
        Appointments(doctorId)
            .OrderByDescending(a => a.LastUpdateDate ?? a.CreationDate).ThenByDescending(a => a.Id)
            .Take(take)
            .Select(a => new DashboardActivityModel
            {
                AppointmentId = a.Id,
                PatientName = a.Patient!.Name,
                Status = (AppointmentStatus)a.Status,
                IsNew = a.LastUpdateDate == null,
                Date = a.LastUpdateDate ?? a.CreationDate
            })
            .ToListAsync();

    public async Task<(int RemindersLast24Hours, int SentThisMonth)> GetMessagesAsync(int doctorId, DateOnly monthStart)
    {
        var thisMonth = ClinicClock.StartUtc(monthStart);
        var messages = context.Set<WhatsAppMessage>().Where(m => m.FkDoctorId == doctorId);

        return (
            await messages.CountAsync(m => m.SentAt >= DateTime.UtcNow.AddHours(-24)
                && (m.MessageType == (int)WhatsAppMessageType.Reminder || m.MessageType == (int)WhatsAppMessageType.ReminderSoon)),
            await messages.CountAsync(m => m.SentAt >= thisMonth));
    }

    private IQueryable<Appointment> Appointments(int doctorId) =>
        context.Set<Appointment>().AsNoTracking().Where(a => a.FkDoctorId == doctorId);
}
