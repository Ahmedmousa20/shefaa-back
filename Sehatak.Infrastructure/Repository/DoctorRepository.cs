using Microsoft.EntityFrameworkCore;
using Sehatak.Core.Entities;
using Sehatak.Infrastructure.Persistence;

namespace Sehatak.Infrastructure.Repository;

public class DoctorRepository(ApplicationDbContext context) : GenericRepository<Doctor>(context), IDoctorRepository
{
    public Task<Doctor?> GetProfileAsync(int id) => WithDetails().AsNoTracking().FirstOrDefaultAsync(d => d.Id == id);

    public Task<Doctor?> GetForUpdateAsync(int id) => WithDetails().FirstOrDefaultAsync(d => d.Id == id);

    public Task<Doctor?> GetPageAsync(string slug) => Page().FirstOrDefaultAsync(d => d.Slug == slug && d.IsActive);

    public Task<Doctor?> GetPageAsync(int id) => Page().FirstOrDefaultAsync(d => d.Id == id);

    public Task<Doctor?> GetPageForUpdateAsync(int id) => WithPageContent(GetAll()).FirstOrDefaultAsync(d => d.Id == id);

    private IQueryable<Doctor> Page() =>
        WithPageContent(WithDetails())
            .Include(d => d.Branches).ThenInclude(b => b.WorkingDays)
            .Include(d => d.Branches).ThenInclude(b => b.City)
            .AsNoTracking();

    private static IQueryable<Doctor> WithPageContent(IQueryable<Doctor> doctors) =>
        doctors.Include(d => d.PageSections).Include(d => d.PageTexts).Include(d => d.PortfolioItems).AsSplitQuery();

    private IQueryable<Doctor> WithDetails() =>
        GetAll().Include(d => d.Specialty).Include(d => d.Qualifications).Include(d => d.Services).AsSplitQuery();
}
