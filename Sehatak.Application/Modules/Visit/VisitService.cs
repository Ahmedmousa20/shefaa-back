using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Sehatak.Application.Generic;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Infrastructure.Repository;

namespace Sehatak.Application.Modules.Visit;

public class VisitService : GenericService<Core.Entities.Visit, VisitModel, IGenericRepository<Core.Entities.Visit>, BaseFilterParams>, IVisitService
{
    public VisitService(IGenericRepository<Core.Entities.Visit> repository, IMapper mapper)
        : base(repository, mapper) { }

    public async Task<IEnumerable<VisitModel>> GetByPatientIdAsync(int patientId)
    {
        var visits = await _repository
            .FindByCondition(v => v.FkPatientId == patientId)
            .Include(v => v.Attachments)
            .Include(v => v.Prescriptions)
            .OrderByDescending(v => v.VisitDate)
            .ToListAsync();

        return _mapper.Map<IEnumerable<VisitModel>>(visits);
    }

    public async Task<IEnumerable<VisitModel>> GetByDoctorIdAsync(int doctorId)
    {
        var visits = await _repository
            .FindByCondition(v => v.FkDoctorId == doctorId)
            .Include(v => v.Patient)
            .OrderByDescending(v => v.VisitDate)
            .ToListAsync();

        return _mapper.Map<IEnumerable<VisitModel>>(visits);
    }
}
