using Sehatak.Application.Generic;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;

namespace Sehatak.Application.Modules.WhatsApp;

public interface IWhatsAppService : IGenericService<Core.Entities.WhatsAppMessage, WhatsAppMessageModel, BaseFilterParams>
{
    bool IsConnected { get; }
    Task<(int Sent, int? Limit)> GetMonthlyUsageAsync(int doctorId);
    Task<IEnumerable<WhatsAppMessageModel>> GetByDoctorIdAsync(int doctorId);
}
