using Sehatak.Application.Generic;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;

namespace Sehatak.Application.Modules.Referral;

public interface IReferralService : IGenericService<Core.Entities.Referral, ReferralModel, BaseFilterParams>
{
    Task<IEnumerable<ReferralModel>> GetByDoctorIdAsync(int doctorId);
}
