using Microsoft.EntityFrameworkCore;
using Sehatak.Core.Entities;
using Sehatak.Infrastructure.Persistence;

namespace Sehatak.Infrastructure.Repository;

public class DoctorRepository(ApplicationDbContext context) : GenericRepository<Doctor>(context), IDoctorRepository
{
    public Task<Doctor?> GetProfileAsync(int id) => WithDetails().AsNoTracking().FirstOrDefaultAsync(d => d.Id == id);

    public Task<Doctor?> GetForUpdateAsync(int id) => WithDetails().FirstOrDefaultAsync(d => d.Id == id);

    private IQueryable<Doctor> WithDetails() =>
        GetAll().Include(d => d.Specialty).Include(d => d.Qualifications).Include(d => d.Services).AsSplitQuery();
}
