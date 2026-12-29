using AutoMapper;
using Sehatak.Core.Common;
using Sehatak.Core.Enums;
using Sehatak.Core.Models;
using Sehatak.Core.Models.Dashboard;
using Sehatak.Infrastructure.Repository;

namespace Sehatak.Application.Modules.Dashboard;

public class DashboardService(
    IDashboardRepository dashboardRepository,
    IAppointmentRepository appointmentRepository,
    IAccountRepository accountRepository,
    IMapper mapper) : IDashboardService
{
    private const int TrendDays = 14;
    private const int TrendMonths = 6;
    private const int ListSize = 5;

    // The order of the queue. A status that isn't here is over.
    private static readonly List<AppointmentStatus> QueueOrder =
        [AppointmentStatus.WithDoctor, AppointmentStatus.CheckedIn, AppointmentStatus.Confirmed, AppointmentStatus.Pending];

    public async Task<DashboardOverviewModel> GetOverviewAsync(int doctorId)
    {
        var now = ClinicClock.Now;
        var today = DateOnly.FromDateTime(now);
        var monthStart = new DateOnly(today.Year, today.Month, 1);
        var firstMonth = monthStart.AddMonths(1 - TrendMonths);
        var firstDay = today.AddDays(1 - TrendDays);
        var months = Enumerable.Range(0, TrendMonths).Select(i => firstMonth.AddMonths(i)).ToList();
        var days = Enumerable.Range(0, TrendDays).Select(i => firstDay.AddDays(i));

        var todays = await appointmentRepository.GetByDateAsync(doctorId, today);
        var upcoming = todays
            .Where(a => QueueOrder.Contains((AppointmentStatus)a.Status))
            .OrderBy(a => QueueRank(a.Status))
            .ThenByDescending(a => a.IsUrgent)
            .ThenBy(a => a.TimeSlot)
            .ThenBy(a => a.Id)
            .ToList();

        var bookings = await dashboardRepository.GetBookingsAsync(doctorId, monthStart, today);
        bookings.Daily = FillGaps(days, await dashboardRepository.GetBookingsByDayAsync(doctorId, firstDay));
        bookings.Monthly = FillGaps(months, await dashboardRepository.GetBookingsByMonthAsync(doctorId, firstMonth));

        var moneyDays = await accountRepository.GetDaysAsync(doctorId, firstMonth, today);
        var revenue = FillGaps(months, moneyDays
            .GroupBy(d => new DateOnly(d.Date.Year, d.Date.Month, 1))
            .Select(g => new DashboardPointModel { Date = g.Key, Value = g.Sum(d => d.Received) })
            .ToList());
        var otherCharges = (await accountRepository.GetChargesOfDayAsync(doctorId, today)).Where(c => c.ChargeId != null);

        var todaySummary = Summarize(todays, upcoming.Count);
        todaySummary.Collected = moneyDays.FirstOrDefault(d => d.Date == today)?.Received ?? 0;
        todaySummary.Uncollected += otherCharges.Sum(c => c.Remaining);

        var (pending, pendingCount) = await dashboardRepository.GetPendingOnlineAsync(doctorId, today, ListSize);
        var (remindersLast24Hours, sentThisMonth) = await dashboardRepository.GetMessagesAsync(doctorId, monthStart);

        return new DashboardOverviewModel
        {
            Today = todaySummary,
            Patients = await dashboardRepository.GetPatientsAsync(doctorId, monthStart),
            Bookings = bookings,
            Revenue = new DashboardRevenueModel
            {
                ThisMonth = revenue[^1].Value,
                LastMonth = revenue[^2].Value,
                Monthly = revenue
            },
            NextAppointment = mapper.Map<AppointmentModel?>(upcoming
                .Where(a => a.Status != (int)AppointmentStatus.WithDoctor && today.ToDateTime(a.TimeSlot) >= now)
                .MinBy(a => a.TimeSlot)),
            UpcomingToday = mapper.Map<List<AppointmentModel>>(upcoming.Take(ListSize)),
            PendingOnline = mapper.Map<List<AppointmentModel>>(pending),
            PendingOnlineCount = pendingCount,
            Activity = await dashboardRepository.GetActivityAsync(doctorId, ListSize),
            RemindersLast24Hours = remindersLast24Hours,
            WhatsAppMessagesThisMonth = sentThisMonth
        };
    }

    private static DashboardTodayModel Summarize(List<Core.Entities.Appointment> todays, int remaining)
    {
        // Nobody owes a fee for a visit that didn't happen
        var active = todays
            .Where(a => (AppointmentStatus)a.Status is not (AppointmentStatus.Cancelled or AppointmentStatus.NoShow))
            .ToList();

        return new DashboardTodayModel
        {
            Total = active.Count,
            Completed = active.Count(a => a.Status == (int)AppointmentStatus.Completed),
            Remaining = remaining,
            Waiting = active.Count(a => a.Status == (int)AppointmentStatus.CheckedIn),
            Uncollected = active.Where(a => a.PaymentStatus == (int)PaymentStatus.Unpaid).Sum(a => a.FeeAmount ?? 0)
        };
    }

    private static int QueueRank(int status) => QueueOrder.IndexOf((AppointmentStatus)status);

    private static List<DashboardPointModel> FillGaps(IEnumerable<DateOnly> dates, List<DashboardPointModel> points)
    {
        var values = points.ToDictionary(p => p.Date, p => p.Value);
        return dates.Select(d => new DashboardPointModel { Date = d, Value = values.GetValueOrDefault(d) }).ToList();
    }
}
