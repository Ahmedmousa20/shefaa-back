using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Sehatak.Application.Generic;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Infrastructure.Repository;

namespace Sehatak.Application.Modules.Referral;

public class ReferralService : GenericService<Core.Entities.Referral, ReferralModel, IGenericRepository<Core.Entities.Referral>, BaseFilterParams>, IReferralService
{
    public ReferralService(IGenericRepository<Core.Entities.Referral> repository, IMapper mapper)
        : base(repository, mapper) { }

    public async Task<IEnumerable<ReferralModel>> GetByDoctorIdAsync(int doctorId)
    {
        var referrals = await _repository
            .FindByCondition(r => r.FkReferrerDoctorId == doctorId)
            .OrderByDescending(r => r.CreationDate)
            .ToListAsync();

        return _mapper.Map<IEnumerable<ReferralModel>>(referrals);
    }
}
