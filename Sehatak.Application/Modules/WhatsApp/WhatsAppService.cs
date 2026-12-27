using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Sehatak.Application.Generic;
using Sehatak.Application.Modules.Subscription;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Infrastructure.Repository;

namespace Sehatak.Application.Modules.WhatsApp;

public class WhatsAppService : GenericService<Core.Entities.WhatsAppMessage, WhatsAppMessageModel, IGenericRepository<Core.Entities.WhatsAppMessage>, BaseFilterParams>, IWhatsAppService
{
    private readonly ISubscriptionService _subscriptionService;
    private readonly IWhatsAppSender _sender;

    public WhatsAppService(
        IGenericRepository<Core.Entities.WhatsAppMessage> repository,
        ISubscriptionService subscriptionService,
        IWhatsAppSender sender,
        IMapper mapper)
        : base(repository, mapper)
    {
        _subscriptionService = subscriptionService;
        _sender = sender;
    }

    public bool IsConnected => _sender.IsConnected;

    public async Task<(int Sent, int? Limit)> GetMonthlyUsageAsync(int doctorId)
    {
        var usage = (await _subscriptionService.GetPlanLimitsUsageAsync(doctorId))?.WhatsAppMessages;
        return (usage?.Used ?? 0, usage == null ? 0 : usage.Limit);
    }

    public async Task<IEnumerable<WhatsAppMessageModel>> GetByDoctorIdAsync(int doctorId)
    {
        var messages = await _repository
            .FindByCondition(m => m.FkDoctorId == doctorId)
            .OrderByDescending(m => m.CreationDate)
            .Take(100)
            .ToListAsync();

        return _mapper.Map<IEnumerable<WhatsAppMessageModel>>(messages);
    }
}
