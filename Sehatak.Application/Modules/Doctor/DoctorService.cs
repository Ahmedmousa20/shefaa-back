using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Sehatak.Application.Generic;
using Sehatak.Core.Exceptions;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Infrastructure.Repository;

namespace Sehatak.Application.Modules.Doctor;

public class DoctorService : GenericService<Core.Entities.Doctor, DoctorModel, IGenericRepository<Core.Entities.Doctor>, DoctorFilterParams>, IDoctorService
{
    public DoctorService(IGenericRepository<Core.Entities.Doctor> repository, IMapper mapper)
        : base(repository, mapper) { }

    public async Task<DoctorModel?> GetBySlugAsync(string slug)
    {
        var doctor = await _repository.FindByCondition(d => d.Slug == slug && d.IsActive)
            .Include(d => d.Specialty)
            .FirstOrDefaultAsync();

        return doctor == null ? null : _mapper.Map<DoctorModel>(doctor);
    }

    public async Task<DoctorModel?> GetByEmailAsync(string email)
    {
        var doctor = await _repository.FindByCondition(d => d.Email == email)
            .FirstOrDefaultAsync();

        return doctor == null ? null : _mapper.Map<DoctorModel>(doctor);
    }

    public async Task<bool> IsSlugAvailableAsync(string slug)
    {
        return !await _repository.FindByCondition(d => d.Slug == slug).IgnoreQueryFilters().AnyAsync();
    }

    public async Task UpdateProfilePhotoAsync(int doctorId, string photoUrl)
    {
        var doctor = await _repository.GetByIdAsync(doctorId)
            ?? throw new NotFoundException($"Doctor {doctorId} not found.");

        doctor.PhotoUrl = photoUrl;
        _repository.Update(doctor);
        await _repository.SaveChangesAsync();
    }

    public async Task<IEnumerable<string>> GetQualificationsAsync(int doctorId)
    {
        var doctor = await _repository.FindByCondition(d => d.Id == doctorId)
            .Include(d => d.Qualifications)
            .FirstOrDefaultAsync()
            ?? throw new NotFoundException($"Doctor {doctorId} not found.");

        return doctor.Qualifications.OrderBy(q => q.SortOrder).Select(q => q.Title);
    }

    public async Task UpdateQualificationsAsync(int doctorId, IEnumerable<string> qualifications)
    {
        var doctor = await _repository.FindByCondition(d => d.Id == doctorId)
            .Include(d => d.Qualifications)
            .FirstOrDefaultAsync()
            ?? throw new NotFoundException($"Doctor {doctorId} not found.");

        // Remove existing
        doctor.Qualifications.Clear();

        // Add new
        var sortOrder = 0;
        foreach (var q in qualifications)
        {
            doctor.Qualifications.Add(new Core.Entities.DoctorQualification
            {
                FkDoctorId = doctorId,
                Title = q,
                SortOrder = sortOrder++,
                CreationDate = DateTime.UtcNow
            });
        }

        _repository.Update(doctor);
        await _repository.SaveChangesAsync();
    }

    public async Task<IEnumerable<string>> GetServicesAsync(int doctorId)
    {
        var doctor = await _repository.FindByCondition(d => d.Id == doctorId)
            .Include(d => d.Services)
            .FirstOrDefaultAsync()
            ?? throw new NotFoundException($"Doctor {doctorId} not found.");

        return doctor.Services.OrderBy(s => s.SortOrder).Select(s => s.Name);
    }

    public async Task UpdateServicesAsync(int doctorId, IEnumerable<string> services)
    {
        var doctor = await _repository.FindByCondition(d => d.Id == doctorId)
            .Include(d => d.Services)
            .FirstOrDefaultAsync()
            ?? throw new NotFoundException($"Doctor {doctorId} not found.");

        doctor.Services.Clear();

        var sortOrder = 0;
        foreach (var s in services)
        {
            doctor.Services.Add(new Core.Entities.DoctorServiceEntity
            {
                FkDoctorId = doctorId,
                Name = s,
                SortOrder = sortOrder++,
                CreationDate = DateTime.UtcNow
            });
        }

        _repository.Update(doctor);
        await _repository.SaveChangesAsync();
    }
}
