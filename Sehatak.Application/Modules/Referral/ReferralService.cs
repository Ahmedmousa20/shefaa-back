using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Sehatak.Application.Generic;
using Sehatak.Core.Common;
using Sehatak.Core.Exceptions;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Core.Models.SharedModels.Response;
using Sehatak.Infrastructure.Repository;

namespace Sehatak.Application.Modules.Referral;

public class ReferralService : GenericService<Core.Entities.Referral, ReferralModel, IGenericRepository<Core.Entities.Referral>, BaseFilterParams>, IReferralService
{
    public ReferralService(IGenericRepository<Core.Entities.Referral> repository, IMapper mapper)
        : base(repository, mapper) { }

    public override async Task<ApiResponse<ReferralModel>> AddAsync(ReferralModel dto)
    {
        dto.ColleagueName = dto.ColleagueName?.Trim() ?? string.Empty;
        dto.ColleagueSpecialty = string.IsNullOrWhiteSpace(dto.ColleagueSpecialty) ? null : dto.ColleagueSpecialty.Trim();
        dto.Note = string.IsNullOrWhiteSpace(dto.Note) ? null : dto.Note.Trim();

        if (dto.ColleagueName.Length is < 2 or > 200)
            throw new BusinessValidationException("Enter your colleague's name.", "REFERRAL.NAME_REQUIRED");
        if (!MobileNumber.TryNormalize(dto.ColleagueMobile, out var mobile))
            throw new BusinessValidationException("Enter a valid mobile number.", "BOOKING.INVALID_MOBILE");
        if (dto.ColleagueSpecialty?.Length > 200 || dto.Note?.Length > 500)
            throw new BusinessValidationException("The text is too long.", "SETTINGS.TEXT_TOO_LONG");
        if (await _repository.AnyAsync(r => r.ColleagueMobile == mobile))
            throw new ConflictException("You already referred this colleague.", "REFERRAL.ALREADY_SENT");

        dto.ColleagueMobile = mobile;
        // The platform decides these, not the request
        dto.Id = 0;
        dto.Status = "pending";
        dto.CreationDate = DateTime.UtcNow;
        return await base.AddAsync(dto);
    }

    public async Task<IEnumerable<ReferralModel>> GetByDoctorIdAsync(int doctorId)
    {
        var referrals = await _repository
            .FindByCondition(r => r.FkReferrerDoctorId == doctorId)
            .OrderByDescending(r => r.CreationDate)
            .ToListAsync();

        return _mapper.Map<IEnumerable<ReferralModel>>(referrals);
    }
}
