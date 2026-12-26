using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Sehatak.Application.Constants;
using Sehatak.Application.Generic;
using Sehatak.Core.Enums;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Infrastructure.Repository;

namespace Sehatak.Application.Modules.WhatsApp;

public class WhatsAppService : GenericService<Core.Entities.WhatsAppMessage, WhatsAppMessageModel, IGenericRepository<Core.Entities.WhatsAppMessage>, BaseFilterParams>, IWhatsAppService
{
    private readonly IGenericRepository<Core.Entities.Subscription> _subscriptionRepo;

    public WhatsAppService(
        IGenericRepository<Core.Entities.WhatsAppMessage> repository,
        IGenericRepository<Core.Entities.Subscription> subscriptionRepo,
        IMapper mapper)
        : base(repository, mapper)
    {
        _subscriptionRepo = subscriptionRepo;
    }

    public async Task<(int Sent, int Limit)> GetMonthlyUsageAsync(int doctorId)
    {
        var startOfMonth = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);

        var sent = await _repository
            .FindByCondition(m => m.FkDoctorId == doctorId && m.CreationDate >= startOfMonth)
            .CountAsync();

        // Get current plan limit
        var subscription = await _subscriptionRepo
            .FindByCondition(s => s.FkDoctorId == doctorId
                && (s.Status == (int)SubscriptionStatus.Active || s.Status == (int)SubscriptionStatus.Trial))
            .OrderByDescending(s => s.CreationDate)
            .FirstOrDefaultAsync();

        var plan = subscription?.Status == (int)SubscriptionStatus.Trial
            ? SubscriptionPlan.Trial
            : (SubscriptionPlan)(subscription?.Plan ?? 0);

        var limit = PlanLimits.Plans.TryGetValue(plan, out var config) ? config.WhatsAppMessages : 0;

        return (sent, limit);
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
