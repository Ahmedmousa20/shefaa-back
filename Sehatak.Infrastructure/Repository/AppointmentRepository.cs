using Microsoft.EntityFrameworkCore;
using Sehatak.Core.Common;
using Sehatak.Core.Entities;
using Sehatak.Core.Enums;
using Sehatak.Core.FilterParams;
using Sehatak.Infrastructure.Persistence;

namespace Sehatak.Infrastructure.Repository;

public class AppointmentRepository(ApplicationDbContext context)
    : GenericRepository<Appointment>(context), IAppointmentRepository
{
    public Task<List<Appointment>> GetReservedAsync(int branchId, DateOnly date, int? exceptId = null) =>
        FindByCondition(a => a.FkBranchId == branchId
                && a.AppointmentDate == date
                && a.TimeSlot != null
                && a.Id != exceptId
                && a.Status != (int)AppointmentStatus.Cancelled
                && a.Status != (int)AppointmentStatus.NoShow)
            .ToListAsync();

    public Task<int> CountOnlineWithoutTimeAsync(int branchId, DateOnly date) =>
        CountAsync(a => a.FkBranchId == branchId
            && a.AppointmentDate == date
            && a.TimeSlot == null
            && a.BookingSource == (int)BookingSource.Online
            && a.Status != (int)AppointmentStatus.Cancelled);

    public Task<int> CountComingOnlineAsync(int doctorId, string mobile, DateOnly fromDate) =>
        CountAsync(a => a.FkDoctorId == doctorId
            && a.AppointmentDate >= fromDate
            && a.BookingSource == (int)BookingSource.Online
            && (a.Status == (int)AppointmentStatus.Pending || a.Status == (int)AppointmentStatus.Confirmed)
            && (a.FkPatientId != null ? a.Patient!.Mobile : a.BookedMobile) == mobile);

    public Task<Appointment?> GetFollowUpAsync(int sourceAppointmentId) =>
        GetAll().FirstOrDefaultAsync(a => a.FkSourceAppointmentId == sourceAppointmentId
            && a.Status != (int)AppointmentStatus.Cancelled
            && a.Status != (int)AppointmentStatus.NoShow);

    public Task<List<Appointment>> GetByDateAsync(int doctorId, DateOnly date) =>
        FindByCondition(a => a.FkDoctorId == doctorId && a.AppointmentDate == date)
            .Include(a => a.Patient)
            .Include(a => a.Branch)
            .ToListAsync();

    public async Task<(List<Appointment> Items, int Total)> SearchAsync(
        AppointmentFilterParams filter, int pageNumber, int pageSize)
    {
        var query = GetAll().AsNoTracking();

        if (filter.FromDate is { } from) query = query.Where(a => a.AppointmentDate >= from);
        if (filter.ToDate is { } to) query = query.Where(a => a.AppointmentDate <= to);
        if (filter.PatientId is { } patientId) query = query.Where(a => a.FkPatientId == patientId);
        if (filter.BranchId is { } branchId) query = query.Where(a => a.FkBranchId == branchId);
        if (filter.VisitType is { } visitType) query = query.Where(a => a.VisitType == (int)visitType);
        if (filter.BookingSource is { } source) query = query.Where(a => a.BookingSource == (int)source);

        if (filter.Statuses is { Count: > 0 })
        {
            var statuses = filter.Statuses.Select(s => (int)s).ToList();
            query = query.Where(a => statuses.Contains(a.Status));
        }

        var search = MobileNumber.ToLatinDigits(filter.Search ?? string.Empty).Trim().ToLowerInvariant();
        if (search.Length > 0)
            query = query.Where(a => a.FkPatientId != null
                ? a.Patient!.Name.ToLower().Contains(search) || a.Patient.Mobile.Contains(search)
                : a.BookedName!.ToLower().Contains(search) || a.BookedMobile!.Contains(search));

        var total = await query.CountAsync();

        var byDay = filter is { FromDate: null, ToDate: not null } or { PatientId: not null }
            ? query.OrderByDescending(a => a.AppointmentDate)
            : query.OrderBy(a => a.AppointmentDate);

        var items = await byDay
            .ThenBy(a => a.Status == (int)AppointmentStatus.WithDoctor ? 0
                : a.Status > (int)AppointmentStatus.WithDoctor ? a.Status
                : a.IsUrgent ? 1
                : a.Status == (int)AppointmentStatus.CheckedIn ? 2
                : 3)
            .ThenBy(a => a.QueueNumber)
            .ThenBy(a => a.TimeSlot)
            .ThenBy(a => a.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Include(a => a.Patient)
            .Include(a => a.Branch)
            .ToListAsync();

        return (items, total);
    }

    public async Task<int> GetLastQueueNumberAsync(int doctorId, DateOnly date) =>
        await FindByCondition(a => a.FkDoctorId == doctorId && a.AppointmentDate == date)
            .MaxAsync(a => a.QueueNumber) ?? 0;

    public Task<string?> GetPatientInExamAsync(int doctorId, DateOnly fromDate) =>
        FindByCondition(a => a.FkDoctorId == doctorId
                && a.AppointmentDate >= fromDate
                && a.Status == (int)AppointmentStatus.WithDoctor)
            .Select(a => a.Patient!.Name)
            .FirstOrDefaultAsync();
}
