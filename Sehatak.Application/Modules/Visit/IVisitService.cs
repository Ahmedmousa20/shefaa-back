using Sehatak.Application.Generic;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;

namespace Sehatak.Application.Modules.Visit;

public interface IVisitService : IGenericService<Core.Entities.Visit, VisitModel, BaseFilterParams>
{
    Task<IEnumerable<VisitModel>> GetByPatientIdAsync(int patientId);

    /// <summary>Writes the notes and the prescription of an appointment. The first save adds the visit, later ones change it.</summary>
    Task<VisitModel> SaveAsync(VisitModel model);
}
