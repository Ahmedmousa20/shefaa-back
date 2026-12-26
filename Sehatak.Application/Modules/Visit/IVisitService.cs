using Sehatak.Application.Generic;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;

namespace Sehatak.Application.Modules.Visit;

public interface IVisitService : IGenericService<Core.Entities.Visit, VisitModel, BaseFilterParams>
{
    Task<IEnumerable<VisitModel>> GetByPatientIdAsync(int patientId);
    Task<IEnumerable<VisitModel>> GetByDoctorIdAsync(int doctorId);
}
