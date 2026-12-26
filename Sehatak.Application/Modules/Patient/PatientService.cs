using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Sehatak.Application.Generic;
using Sehatak.Core.Entities;
using Sehatak.Core.Exceptions;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Infrastructure.Repository;

namespace Sehatak.Application.Modules.Patient;

public class PatientService : GenericService<Core.Entities.Patient, PatientModel, IGenericRepository<Core.Entities.Patient>, PatientFilterParams>, IPatientService
{
    private readonly IGenericRepository<PatientChronicDisease> _chronicDiseaseRepo;

    public PatientService(
        IGenericRepository<Core.Entities.Patient> repository,
        IGenericRepository<PatientChronicDisease> chronicDiseaseRepo,
        IMapper mapper)
        : base(repository, mapper)
    {
        _chronicDiseaseRepo = chronicDiseaseRepo;
    }

    public async Task<PatientModel> GetOrCreateByMobileAsync(string mobile, string name, int doctorId)
    {
        var existing = await _repository
            .FindByCondition(p => p.FkDoctorId == doctorId && p.Mobile == mobile)
            .FirstOrDefaultAsync();

        if (existing != null)
            return _mapper.Map<PatientModel>(existing);

        var patient = new Core.Entities.Patient
        {
            FkDoctorId = doctorId,
            Name = name,
            Mobile = mobile,
            CreationDate = DateTime.UtcNow
        };

        await _repository.AddAsync(patient);
        await _repository.SaveChangesAsync();

        // Auto-generate patient code after ID is assigned
        patient.PatientCode = "P" + patient.Id.ToString("D4");
        _repository.Update(patient);
        await _repository.SaveChangesAsync();

        return _mapper.Map<PatientModel>(patient);
    }

    public async Task UpdateChronicDiseasesAsync(int patientId, List<string> diseases)
    {
        var patient = await _repository.GetByIdAsync(patientId)
            ?? throw new NotFoundException($"Patient {patientId} not found.");

        // Remove existing
        var existing = await _chronicDiseaseRepo
            .FindByCondition(cd => cd.FkPatientId == patientId)
            .ToListAsync();
        _chronicDiseaseRepo.RemoveRange(existing);

        // Add new
        foreach (var disease in diseases)
        {
            await _chronicDiseaseRepo.AddAsync(new PatientChronicDisease
            {
                FkPatientId = patientId,
                DiseaseName = disease
            });
        }

        await _chronicDiseaseRepo.SaveChangesAsync();
    }

    public async Task<IEnumerable<PatientModel>> GetByDoctorIdAsync(int doctorId)
    {
        var patients = await _repository
            .FindByCondition(p => p.FkDoctorId == doctorId)
            .Include(p => p.ChronicDiseases)
            .OrderByDescending(p => p.CreationDate)
            .ToListAsync();

        return _mapper.Map<IEnumerable<PatientModel>>(patients);
    }
}
