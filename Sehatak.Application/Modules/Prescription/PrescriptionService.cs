using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Sehatak.Application.Generic;
using Sehatak.Core.Entities;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Infrastructure.Repository;

namespace Sehatak.Application.Modules.Prescription;

public class PrescriptionService : GenericService<Core.Entities.Prescription, PrescriptionModel, IGenericRepository<Core.Entities.Prescription>, BaseFilterParams>, IPrescriptionService
{
    private readonly IGenericRepository<PrescriptionChange> _changeRepo;

    public PrescriptionService(
        IGenericRepository<Core.Entities.Prescription> repository,
        IGenericRepository<PrescriptionChange> changeRepo,
        IMapper mapper)
        : base(repository, mapper)
    {
        _changeRepo = changeRepo;
    }

    public async Task<IEnumerable<PrescriptionChangeModel>> GetChangesAsync(int prescriptionId)
    {
        var changes = await _changeRepo.ListAsync(c => c.FkPrescriptionId == prescriptionId);
        return changes.OrderByDescending(c => c.Id).Select(PrescriptionRules.ToModel);
    }

    public async Task<IEnumerable<PrescriptionModel>> GetByVisitIdAsync(int visitId)
    {
        var prescriptions = await _repository
            .FindByCondition(p => p.FkVisitId == visitId)
            .OrderByDescending(p => p.CreationDate)
            .ToListAsync();

        return _mapper.Map<IEnumerable<PrescriptionModel>>(prescriptions);
    }
}
