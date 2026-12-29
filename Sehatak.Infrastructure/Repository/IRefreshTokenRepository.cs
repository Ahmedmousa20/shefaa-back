using Sehatak.Core.Entities;

namespace Sehatak.Infrastructure.Repository;

public interface IRefreshTokenRepository : IGenericRepository<RefreshToken>
{
    Task<RefreshToken?> GetByHashAsync(string tokenHash);

    /// <summary>Marks the token as used. False when another request used or revoked it first.</summary>
    Task<bool> ConsumeAsync(int id);

    /// <summary>Signs the doctor (or, with an id, one assistant) out of every device.</summary>
    Task RevokeAllAsync(int doctorId, int? assistantId);
}
