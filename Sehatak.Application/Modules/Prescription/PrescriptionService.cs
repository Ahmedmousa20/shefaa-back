using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Sehatak.Application.Generic;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Infrastructure.Repository;

namespace Sehatak.Application.Modules.Prescription;

public class PrescriptionService : GenericService<Core.Entities.Prescription, PrescriptionModel, IGenericRepository<Core.Entities.Prescription>, BaseFilterParams>, IPrescriptionService
{
    public PrescriptionService(IGenericRepository<Core.Entities.Prescription> repository, IMapper mapper)
        : base(repository, mapper) { }

    public async Task<IEnumerable<PrescriptionModel>> GetByVisitIdAsync(int visitId)
    {
        var prescriptions = await _repository
            .FindByCondition(p => p.FkVisitId == visitId)
            .OrderByDescending(p => p.CreationDate)
            .ToListAsync();

        return _mapper.Map<IEnumerable<PrescriptionModel>>(prescriptions);
    }
}
