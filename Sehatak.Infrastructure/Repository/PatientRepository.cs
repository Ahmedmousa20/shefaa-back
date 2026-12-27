using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Sehatak.Core.Common;
using Sehatak.Core.Entities;
using Sehatak.Core.Enums;
using Sehatak.Core.FilterParams;
using Sehatak.Infrastructure.Persistence;

namespace Sehatak.Infrastructure.Repository;

public class PatientRepository(ApplicationDbContext context) : GenericRepository<Patient>(context), IPatientRepository
{
    private static readonly Expression<Func<Patient, PatientWithStats>> WithStats = p => new PatientWithStats(
        p,
        p.Appointments.Count(a => a.Status == (int)AppointmentStatus.Completed),
        p.Appointments.Where(a => a.Status != (int)AppointmentStatus.Cancelled).Max(a => (DateOnly?)a.AppointmentDate));

    public async Task<(List<PatientWithStats> Items, int Total)> SearchAsync(
        PatientFilterParams filter, int pageNumber, int pageSize)
    {
        var query = GetAll().AsNoTracking();

        var search = MobileNumber.ToLatinDigits(filter.Search ?? string.Empty).Trim().ToLowerInvariant();
        if (search.Length > 0)
            query = query.Where(p => p.Name.ToLower().Contains(search)
                || p.Mobile.Contains(search)
                || (p.PatientCode != null && p.PatientCode.ToLower().Contains(search)));

        if (filter.Gender is { } gender) query = query.Where(p => p.Gender == (int)gender);
        if (filter.HasChronicDisease is { } hasDisease) query = query.Where(p => p.ChronicDiseases.Any() == hasDisease);

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(p => p.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Include(p => p.ChronicDiseases)
            .Select(WithStats)
            .ToListAsync();

        return (items, total);
    }

    public Task<PatientWithStats?> GetWithStatsAsync(int id) =>
        GetAll().AsNoTracking().Where(p => p.Id == id).Include(p => p.ChronicDiseases).Select(WithStats).FirstOrDefaultAsync();

    public Task<Patient?> GetForUpdateAsync(int id) =>
        GetAll().Include(p => p.ChronicDiseases).FirstOrDefaultAsync(p => p.Id == id);
}
