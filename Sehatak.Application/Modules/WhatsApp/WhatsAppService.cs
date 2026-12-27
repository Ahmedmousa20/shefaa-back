using AutoMapper;
using Sehatak.Application.Generic;
using Sehatak.Application.Modules.Subscription;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Infrastructure.Repository;

namespace Sehatak.Application.Modules.WhatsApp;

public class WhatsAppService : GenericService<Core.Entities.WhatsAppMessage, WhatsAppMessageModel, IWhatsAppMessageRepository, BaseFilterParams>, IWhatsAppService
{
    private readonly ISubscriptionService _subscriptionService;
    private readonly IWhatsAppSender _sender;

    public WhatsAppService(
        IWhatsAppMessageRepository repository,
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

    // The latest ones are enough for the screen
    public async Task<IEnumerable<WhatsAppMessageModel>> GetByDoctorIdAsync(int doctorId) =>
        _mapper.Map<IEnumerable<WhatsAppMessageModel>>(await _repository.GetLatestAsync(doctorId, 100));
}
