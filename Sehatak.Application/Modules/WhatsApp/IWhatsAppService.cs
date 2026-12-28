using Sehatak.Application.Generic;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Application.Modules.WhatsApp;

public interface IWhatsAppService : IGenericService<Core.Entities.WhatsAppMessage, WhatsAppMessageModel, WhatsAppMessageFilterParams>
{
    Task<(int Sent, int? Limit)> GetMonthlyUsageAsync(int doctorId);
    Task<IEnumerable<WhatsAppMessageModel>> GetByDoctorIdAsync(int doctorId);
    Task<PaginatedResult<WhatsAppMessageModel>> SearchAsync(int doctorId, PagingAndSortingParams paging, WhatsAppMessageFilterParams? filter);
    /// <summary>How many messages of each type the log has.</summary>
    Task<List<WhatsAppMessageCountModel>> GetCountsAsync(int doctorId);
    /// <summary>Empties the clinic's log. What was sent still counts in the plan.</summary>
    Task ClearAsync(int doctorId);
}
