using Sehatak.Application.Generic;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;

namespace Sehatak.Application.Modules.Prescription;

public interface IPrescriptionService : IGenericService<Core.Entities.Prescription, PrescriptionModel, BaseFilterParams>
{
    Task<IEnumerable<PrescriptionModel>> GetByVisitIdAsync(int visitId);

    /// <summary>What the prescription said before each change made after its visit ended, newest first.</summary>
    Task<IEnumerable<PrescriptionChangeModel>> GetChangesAsync(int prescriptionId);
}
