using Microsoft.EntityFrameworkCore;
using Sehatak.Application.Common;
using Sehatak.Core.Common;
using Sehatak.Core.Entities;
using Sehatak.Core.Enums;
using Sehatak.Core.Exceptions;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models.Admin;
using Sehatak.Core.Models.Public;
using Sehatak.Core.Models.SharedModels.Response;
using Sehatak.Infrastructure.Repository;

namespace Sehatak.Application.Modules.Demo;

public class DemoRequestService : IDemoRequestService
{
    private readonly IGenericRepository<DemoRequest> _repository;

    public DemoRequestService(IGenericRepository<DemoRequest> repository)
    {
        _repository = repository;
    }

    public async Task CreateAsync(PublicDemoRequestModel model)
    {
        var name = model.Name.Trim();
        if (name.Length < 2) throw new BusinessValidationException("Write your name.", "DEMO.NAME_REQUIRED");
        if (!MobileNumber.TryNormalize(model.Mobile, out var mobile))
            throw new BusinessValidationException("Enter a valid mobile number.", "BOOKING.INVALID_MOBILE");

        // Sending the form again updates the request that is still waiting
        var request = await _repository.GetAll().FirstOrDefaultAsync(r => r.Mobile == mobile && r.ContactedAt == null);
        if (request == null)
        {
            request = new DemoRequest { Mobile = mobile };
            await _repository.AddAsync(request);
        }

        request.Name = name;
        request.ClinicType = (int)model.ClinicType!.Value;
        request.ContactTime = (int)model.ContactTime!.Value;
        request.Note = string.IsNullOrWhiteSpace(model.Note) ? null : model.Note.Trim();
        await _repository.SaveChangesAsync();
    }

    public Task<PaginatedResult<AdminDemoRequestModel>> GetAsync(PagingAndSortingParams paging, AdminDemoRequestFilterParams filter)
    {
        var query = _repository.GetAll().AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var search = MobileNumber.ToLatinDigits(filter.Search.Trim().ToLower());
            query = query.Where(r => r.Name.ToLower().Contains(search) || r.Mobile.Contains(search));
        }

        if (filter.IsContacted != null)
            query = query.Where(r => (r.ContactedAt != null) == filter.IsContacted);

        return query
            // Those still waiting come first
            .OrderBy(r => r.ContactedAt != null)
            .ThenByDescending(r => r.Id)
            .Select(r => new AdminDemoRequestModel
            {
                Id = r.Id,
                ClinicType = (ClinicType)r.ClinicType,
                Name = r.Name,
                Mobile = r.Mobile,
                ContactTime = (ContactTime)r.ContactTime,
                Note = r.Note,
                CreationDate = r.CreationDate,
                ContactedAt = r.ContactedAt
            })
            .ToPaginatedResultAsync(paging);
    }

    public async Task SetContactedAsync(int id, bool isContacted)
    {
        var request = await _repository.GetByIdAsync(id) ?? throw new NotFoundException("DemoRequest", id);
        request.ContactedAt = isContacted ? DateTime.UtcNow : null;
        await _repository.SaveChangesAsync();
    }
}
