using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Sehatak.Application.Generic;
using Sehatak.Application.Modules.Subscription;
using Sehatak.Core.Exceptions;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Infrastructure.Repository;

namespace Sehatak.Application.Modules.Assistant;

public class AssistantService : GenericService<Core.Entities.Assistant, AssistantModel, IGenericRepository<Core.Entities.Assistant>, BaseFilterParams>, IAssistantService
{
    private readonly ISubscriptionService _subscriptionService;

    public AssistantService(
        IGenericRepository<Core.Entities.Assistant> repository,
        ISubscriptionService subscriptionService,
        IMapper mapper)
        : base(repository, mapper)
    {
        _subscriptionService = subscriptionService;
    }

    public async Task<AssistantModel> CreateAssistantAsync(AssistantModel model, int doctorId)
    {
        // Check plan limit
        var withinLimit = await _subscriptionService.CheckPlanLimitAsync(doctorId, "assistants");
        if (!withinLimit)
            throw new PlanLimitExceededException("assistants");

        // Check email uniqueness
        var existing = await _repository
            .FindByCondition(a => a.Email == model.Email)
            .IgnoreQueryFilters() // emails are unique across all doctors
            .AnyAsync();

        if (existing)
            throw new ConflictException($"Email {model.Email} is already in use.");

        var assistant = new Core.Entities.Assistant
        {
            FkDoctorId = doctorId,
            Name = model.Name!,
            Email = model.Email!,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.Password),
            IsActive = true,
            CreationDate = DateTime.UtcNow
        };

        await _repository.AddAsync(assistant);
        await _repository.SaveChangesAsync();

        return _mapper.Map<AssistantModel>(assistant);
    }

    public async Task<AssistantModel?> ValidateCredentialsAsync(string email, string password)
    {
        var assistant = await _repository
            .FindByCondition(a => a.Email == email && a.IsActive)
            .Include(a => a.Doctor)
            .FirstOrDefaultAsync();

        if (assistant == null || !BCrypt.Net.BCrypt.Verify(password, assistant.PasswordHash))
            return null;

        return _mapper.Map<AssistantModel>(assistant);
    }

    public async Task<IEnumerable<AssistantModel>> GetByDoctorIdAsync(int doctorId)
    {
        var assistants = await _repository
            .FindByCondition(a => a.FkDoctorId == doctorId)
            .OrderByDescending(a => a.CreationDate)
            .ToListAsync();

        return _mapper.Map<IEnumerable<AssistantModel>>(assistants);
    }
}
