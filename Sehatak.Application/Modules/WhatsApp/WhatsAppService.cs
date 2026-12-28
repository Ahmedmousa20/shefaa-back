using AutoMapper;
using Sehatak.Application.Generic;
using Sehatak.Application.Modules.Subscription;
using Sehatak.Core.Enums;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Core.Models.SharedModels.Response;
using Sehatak.Infrastructure.Repository;

namespace Sehatak.Application.Modules.WhatsApp;

public class WhatsAppService : GenericService<Core.Entities.WhatsAppMessage, WhatsAppMessageModel, IWhatsAppMessageRepository, WhatsAppMessageFilterParams>, IWhatsAppService
{
    private readonly ISubscriptionService _subscriptionService;

    public WhatsAppService(IWhatsAppMessageRepository repository, ISubscriptionService subscriptionService, IMapper mapper)
        : base(repository, mapper)
    {
        _subscriptionService = subscriptionService;
    }

    public async Task<(int Sent, int? Limit)> GetMonthlyUsageAsync(int doctorId)
    {
        var usage = (await _subscriptionService.GetPlanLimitsUsageAsync(doctorId))?.WhatsAppMessages;
        return (usage?.Used ?? 0, usage == null ? 0 : usage.Limit);
    }

    // The latest ones are enough for the screen
    public async Task<IEnumerable<WhatsAppMessageModel>> GetByDoctorIdAsync(int doctorId) =>
        _mapper.Map<IEnumerable<WhatsAppMessageModel>>((await _repository.SearchAsync(doctorId, new WhatsAppMessageFilterParams(), 1, 100)).Items);

    public async Task<PaginatedResult<WhatsAppMessageModel>> SearchAsync(
        int doctorId, PagingAndSortingParams paging, WhatsAppMessageFilterParams? filter)
    {
        var (items, total) = await _repository.SearchAsync(
            doctorId, filter ?? new WhatsAppMessageFilterParams(), paging.PageNumber, paging.PageSize);

        return new PaginatedResult<WhatsAppMessageModel>
        {
            List = _mapper.Map<List<WhatsAppMessageModel>>(items),
            PaginationInfo = new PagingInfo
            {
                CurrentPage = paging.PageNumber,
                PageSize = paging.PageSize,
                TotalPages = (int)Math.Ceiling(total / (double)paging.PageSize),
                TotalItems = total
            }
        };
    }

    public async Task<List<WhatsAppMessageCountModel>> GetCountsAsync(int doctorId) =>
        (await _repository.GetCountsAsync(doctorId)).Select(c => new WhatsAppMessageCountModel((WhatsAppMessageType)c.Key, c.Value)).ToList();

    public Task ClearAsync(int doctorId) => _repository.ClearAsync(doctorId);
}
