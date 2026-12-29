using System.ComponentModel.DataAnnotations;
using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Sehatak.Application.Constants;
using Sehatak.Application.Generic;
using Sehatak.Application.Modules.Subscription;
using Sehatak.Core.Common;
using Sehatak.Core.Exceptions;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Core.Models.SharedModels.Response;
using Sehatak.Infrastructure.Repository;
using Sehatak.Infrastructure.UnitOfWork;

namespace Sehatak.Application.Modules.Assistant;

public class AssistantService : GenericService<Core.Entities.Assistant, AssistantModel, IGenericRepository<Core.Entities.Assistant>, BaseFilterParams>, IAssistantService
{
    private readonly ISubscriptionService _subscriptionService;
    private readonly IRefreshTokenRepository _refreshTokenRepo;
    private readonly IUnitOfWork _unitOfWork;

    public AssistantService(
        IGenericRepository<Core.Entities.Assistant> repository,
        ISubscriptionService subscriptionService,
        IRefreshTokenRepository refreshTokenRepo,
        IUnitOfWork unitOfWork,
        IMapper mapper)
        : base(repository, mapper)
    {
        _subscriptionService = subscriptionService;
        _refreshTokenRepo = refreshTokenRepo;
        _unitOfWork = unitOfWork;
    }

    public async Task<AssistantModel> CreateAssistantAsync(AssistantModel model, int doctorId)
    {
        await ValidateAsync(model, passwordRequired: true);

        var assistant = new Core.Entities.Assistant
        {
            FkDoctorId = doctorId,
            Name = model.Name,
            Email = model.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.Password),
            IsActive = true
        };

        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            await _subscriptionService.EnsureWithinLimitAsync(doctorId, PlanLimitType.Assistants);
            await _repository.AddAsync(assistant);
            return await _repository.SaveChangesAsync();
        }, PlanLock.For(doctorId));

        return _mapper.Map<AssistantModel>(assistant);
    }

    /// <summary>An empty password keeps the current one. Deactivating or a new password ends every sign-in.</summary>
    public override async Task<ApiResponse<AssistantModel>> UpdateAsync(AssistantModel dto)
    {
        await ValidateAsync(dto, passwordRequired: false);

        var assistant = await _repository.GetByIdAsync(dto.Id)
            ?? throw new NotFoundException($"Assistant {dto.Id} not found.");
        var isReactivated = !assistant.IsActive && dto.IsActive;
        var hasNewPassword = !string.IsNullOrEmpty(dto.Password);

        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            if (isReactivated)
                await _subscriptionService.EnsureWithinLimitAsync(assistant.FkDoctorId, PlanLimitType.Assistants);

            assistant.Name = dto.Name;
            assistant.Email = dto.Email;
            assistant.IsActive = dto.IsActive;
            if (hasNewPassword)
            {
                assistant.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password);
                assistant.PasswordChangedAt = PasswordStamp.Now;
            }
            await _repository.SaveChangesAsync();

            if (hasNewPassword || !dto.IsActive)
                await _refreshTokenRepo.RevokeAllAsync(assistant.FkDoctorId, assistant.Id);
            return true;
        }, PlanLock.For(assistant.FkDoctorId));

        return ApiResponse<AssistantModel>.Success(_mapper.Map<AssistantModel>(assistant));
    }

    private async Task ValidateAsync(AssistantModel model, bool passwordRequired)
    {
        model.Name = model.Name?.Trim() ?? string.Empty;
        model.Email = model.Email?.Trim().ToLowerInvariant() ?? string.Empty;

        if (model.Name.Length is 0 or > 200)
            throw new BusinessValidationException("Enter the assistant's name.", "TEAM.NAME_REQUIRED");
        if (model.Email.Length > 200 || !new EmailAddressAttribute().IsValid(model.Email))
            throw new BusinessValidationException("Enter a valid email.", "TEAM.INVALID_EMAIL");
        if ((passwordRequired || !string.IsNullOrEmpty(model.Password)) && model.Password?.Length is not (>= 8 and <= 72))
            throw new BusinessValidationException("A password has at least 8 characters.", "AUTH.WEAK_PASSWORD");

        var isTaken = await _repository
            .FindByCondition(a => a.Email.ToLower() == model.Email && a.Id != model.Id)
            .IgnoreQueryFilters() // emails are unique across all doctors
            .AnyAsync();
        if (isTaken)
            throw new ConflictException("This email is already in use.", "AUTH.EMAIL_ALREADY_EXISTS");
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
