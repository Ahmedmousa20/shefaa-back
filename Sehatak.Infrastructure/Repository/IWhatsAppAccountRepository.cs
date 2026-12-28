using Sehatak.Core.Entities;
using Sehatak.Core.Enums;

namespace Sehatak.Infrastructure.Repository;

public interface IWhatsAppAccountRepository : IGenericRepository<WhatsAppAccount>
{
    Task<WhatsAppAccount?> GetByDoctorAsync(int doctorId);
    /// <summary>The numbers of all clinics whose doctor is active.</summary>
    Task<List<WhatsAppAccount>> GetAllActiveAsync();
    /// <summary>Whether another clinic linked this number.</summary>
    Task<bool> IsNumberTakenAsync(string phoneNumberId, int doctorId);
    /// <summary>Whether another clinic has a number on the same account at Meta.</summary>
    Task<bool> IsBusinessAccountSharedAsync(string businessAccountId, int doctorId);
    Task SetProblemAsync(int doctorId, WhatsAppAccountProblem? problem);
}
