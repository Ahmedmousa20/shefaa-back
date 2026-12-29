using Microsoft.EntityFrameworkCore;
using Sehatak.Core.Entities;
using Sehatak.Infrastructure.Persistence;

namespace Sehatak.Infrastructure.Repository;

public class RefreshTokenRepository(ApplicationDbContext context)
    : GenericRepository<RefreshToken>(context), IRefreshTokenRepository
{
    public Task<RefreshToken?> GetByHashAsync(string tokenHash) =>
        FindByCondition(t => t.TokenHash == tokenHash)
            .Include(t => t.Doctor)
            .Include(t => t.Assistant)
            .FirstOrDefaultAsync();

    public async Task<bool> ConsumeAsync(int id) =>
        await GetAll()
            .Where(t => t.Id == id && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, DateTime.UtcNow)) == 1;

    public Task RevokeAllAsync(int doctorId, int? assistantId) =>
        GetAll()
            .Where(t => t.FkDoctorId == doctorId && t.FkAssistantId == assistantId && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, DateTime.UtcNow));
}
