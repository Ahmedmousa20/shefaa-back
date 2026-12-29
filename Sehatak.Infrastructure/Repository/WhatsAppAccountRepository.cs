using Microsoft.EntityFrameworkCore;
using Sehatak.Core.Entities;
using Sehatak.Core.Enums;
using Sehatak.Infrastructure.Persistence;

namespace Sehatak.Infrastructure.Repository;

public class WhatsAppAccountRepository(ApplicationDbContext context)
    : GenericRepository<WhatsAppAccount>(context), IWhatsAppAccountRepository
{
    private readonly ApplicationDbContext _context = context;

    public Task<WhatsAppAccount?> GetByDoctorAsync(int doctorId) =>
        _context.WhatsAppAccounts.FirstOrDefaultAsync(a => a.FkDoctorId == doctorId);

    public Task<List<WhatsAppAccount>> GetAllActiveAsync() =>
        _context.WhatsAppAccounts.AsNoTracking().Where(a => a.Doctor!.IsActive).ToListAsync();

    // These two look at the other clinics on purpose, and give back only yes or no
    public Task<bool> IsNumberTakenAsync(string phoneNumberId, int doctorId) =>
        _context.WhatsAppAccounts.IgnoreQueryFilters().AnyAsync(a => a.PhoneNumberId == phoneNumberId && a.FkDoctorId != doctorId);

    public Task<bool> IsBusinessAccountSharedAsync(string businessAccountId, int doctorId) =>
        _context.WhatsAppAccounts.IgnoreQueryFilters().AnyAsync(a => a.BusinessAccountId == businessAccountId && a.FkDoctorId != doctorId);

    public Task SetProblemAsync(int doctorId, WhatsAppAccountProblem? problem) =>
        _context.WhatsAppAccounts
            .Where(a => a.FkDoctorId == doctorId && a.Problem != (int?)problem)
            .ExecuteUpdateAsync(s => s.SetProperty(a => a.Problem, (int?)problem));
}
