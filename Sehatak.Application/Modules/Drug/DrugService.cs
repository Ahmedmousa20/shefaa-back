using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Sehatak.Application.Generic;
using Sehatak.Core.Common;
using Sehatak.Core.Exceptions;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Infrastructure.Repository;
using Sehatak.Infrastructure.UnitOfWork;

namespace Sehatak.Application.Modules.Drug;

public class DrugService : GenericService<Core.Entities.Drug, DrugModel, IDrugRepository, DrugFilterParams>, IDrugService
{
    private const int MinSearchLength = 2;
    private const int MaxSearchLength = 100;
    private const int MaxResults = 20;

    private readonly IUnitOfWork _unitOfWork;

    public DrugService(IDrugRepository repository, IUnitOfWork unitOfWork, IMapper mapper)
        : base(repository, mapper)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IEnumerable<DrugModel>> SearchAsync(string? text)
    {
        if (text == null || text.Trim().Length is < MinSearchLength or > MaxSearchLength || DrugText.Normalize(text) == "") return [];
        return _mapper.Map<IEnumerable<DrugModel>>(await _repository.SearchAsync(text, MaxResults));
    }

    public Task<int> GetOrAddOwnAsync(string name, int doctorId) =>
        // The lock keeps two visits saved at once from adding the same drug twice
        _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var normalized = DrugText.Normalize(name);
            var startOfName = $"| {normalized} ";
            var candidates = await _repository.ListAsync(d =>
                (d.FkDoctorId == null || d.FkDoctorId == doctorId) && d.IsActive && d.SearchText.Contains(startOfName));
            var found = candidates.Find(d =>
                DrugText.Normalize(d.TradeNameEn) == normalized || DrugText.Normalize(d.TradeNameAr) == normalized);
            if (found != null) return found.Id;

            var isArabic = DrugText.HasArabic(name);
            var nameEn = isArabic ? null : name;
            var nameAr = isArabic ? name : null;
            var drug = new Core.Entities.Drug
            {
                FkDoctorId = doctorId,
                TradeNameEn = nameEn,
                TradeNameAr = nameAr,
                Form = (int)DrugText.FindForm(name),
                SearchText = DrugText.BuildSearchText(nameEn, nameAr, null)
            };
            await _repository.AddAsync(drug);
            await _repository.SaveChangesAsync();
            return drug.Id;
        }, $"drugs:{doctorId}");

    public async Task SetActiveAsync(int id, bool isActive)
    {
        var drug = await _repository.GetByIdAsync(id) ?? throw new NotFoundException("Drug", id);
        drug.IsActive = isActive;
        await _repository.SaveChangesAsync();
    }

    // Only the admin lists the drugs, and sees the shared ones: what a doctor typed stays with the doctor
    protected override IQueryable<Core.Entities.Drug> ApplyFilters(IQueryable<Core.Entities.Drug> query, DrugFilterParams filter)
    {
        query = query.Where(d => d.FkDoctorId == null);

        foreach (var word in DrugText.Normalize(filter.Name).Split(' ', StringSplitOptions.RemoveEmptyEntries))
            query = query.Where(d => d.SearchText.Contains(word));

        if (filter.IsActive != null)
            query = query.Where(d => d.IsActive == filter.IsActive);

        return query;
    }
}
