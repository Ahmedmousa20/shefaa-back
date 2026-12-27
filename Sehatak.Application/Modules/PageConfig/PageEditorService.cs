using System.Text.Json;
using AutoMapper;
using Sehatak.Application.Modules.Files;
using Sehatak.Core.Entities;
using Sehatak.Core.Enums;
using Sehatak.Core.Exceptions;
using Sehatak.Core.Models;
using Sehatak.Infrastructure.Repository;
using Sehatak.Infrastructure.UnitOfWork;

namespace Sehatak.Application.Modules.PageConfig;

public class PageEditorService : IPageEditorService
{
    private static readonly ImageRules PhotoRules = new(4 * 1024 * 1024, AllowWebP: true, IsPrivate: false);

    private readonly IDoctorRepository _doctorRepository;
    private readonly IGenericRepository<PageDraft> _draftRepository;
    private readonly IPublicPageService _publicPage;
    private readonly IFileStorageService _fileStorage;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public PageEditorService(
        IDoctorRepository doctorRepository,
        IGenericRepository<PageDraft> draftRepository,
        IPublicPageService publicPage,
        IFileStorageService fileStorage,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _doctorRepository = doctorRepository;
        _draftRepository = draftRepository;
        _publicPage = publicPage;
        _fileStorage = fileStorage;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<PageEditorModel> GetAsync(int doctorId)
    {
        var doctor = await _doctorRepository.GetPageAsync(doctorId)
            ?? throw new NotFoundException($"Doctor {doctorId} not found.");
        var page = await _publicPage.ToModelAsync(doctor);
        var draft = await _draftRepository.FirstOrDefaultAsync(d => d.FkDoctorId == doctorId);

        return new PageEditorModel
        {
            Content = draft == null ? _mapper.Map<PageContentModel>(page) : JsonSerializer.Deserialize<PageContentModel>(draft.Content)!,
            HasDraft = draft != null,
            // The page of an older account went online with its sign-up
            PublishedAt = doctor.PagePublishedAt ?? doctor.CreationDate,
            Page = page
        };
    }

    public async Task<PageEditorModel> SaveDraftAsync(int doctorId, PageContentModel content)
    {
        var json = JsonSerializer.Serialize(PageContentRules.Clean(content, doctorId));

        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var draft = await _draftRepository.FirstOrDefaultAsync(d => d.FkDoctorId == doctorId);
            if (draft == null)
            {
                await _draftRepository.AddAsync(new PageDraft { FkDoctorId = doctorId, Content = json, LastUpdateDate = DateTime.UtcNow });
            }
            else
            {
                draft.Content = json;
                draft.LastUpdateDate = DateTime.UtcNow;
                _draftRepository.Update(draft);
            }
            return await _draftRepository.SaveChangesAsync();
        }, PageLock(doctorId));

        return await GetAsync(doctorId);
    }

    public async Task<PageEditorModel> PublishAsync(int doctorId, PageContentModel content)
    {
        var clean = PageContentRules.Clean(content, doctorId);

        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var doctor = await _doctorRepository.GetPageForUpdateAsync(doctorId)
                ?? throw new NotFoundException($"Doctor {doctorId} not found.");

            doctor.PageTemplate = (int)clean.PageTemplate;
            doctor.PagePublishedAt = DateTime.UtcNow;
            PublishSections(doctor, clean.PageSections);
            PublishText(doctor, "ar", clean.PageTextAr);
            PublishText(doctor, "en", clean.PageTextEn);
            PublishPortfolio(doctor, clean.PortfolioItems);

            var draft = await _draftRepository.FirstOrDefaultAsync(d => d.FkDoctorId == doctorId);
            if (draft != null) _draftRepository.Remove(draft);

            return await _doctorRepository.SaveChangesAsync();
        }, PageLock(doctorId));

        return await GetAsync(doctorId);
    }

    public Task<string> SavePhotoAsync(int doctorId, Stream content) =>
        _fileStorage.SaveImageAsync(content, PageContentRules.PhotoFolder(doctorId), PhotoRules);

    private static string PageLock(int doctorId) => $"page:{doctorId}";

    private static void PublishSections(Core.Entities.Doctor doctor, List<PageContentSectionModel> sections)
    {
        foreach (var (section, index) in sections.Select((section, index) => (section, index)))
        {
            var row = doctor.PageSections.FirstOrDefault(s => s.SectionKey == section.SectionKey);
            if (row == null)
            {
                row = new PageSection { FkDoctorId = doctor.Id, SectionKey = section.SectionKey };
                doctor.PageSections.Add(row);
            }
            row.SortOrder = index;
            row.IsEnabled = section.IsEnabled;
        }
    }

    private static void PublishText(Core.Entities.Doctor doctor, string language, PageContentTextModel text)
    {
        var row = doctor.PageTexts.FirstOrDefault(t => t.Language == language);
        if (row == null)
        {
            row = new PageText { FkDoctorId = doctor.Id, Language = language };
            doctor.PageTexts.Add(row);
        }
        row.Bio = text.Bio;
        row.PatientMessage = text.PatientMessage;
        row.PatientPromise = text.PatientPromise;
        row.LastUpdateDate = DateTime.UtcNow;
    }

    private static void PublishPortfolio(Core.Entities.Doctor doctor, List<PortfolioEntryModel> items)
    {
        doctor.PortfolioItems.Clear();
        foreach (var (item, index) in items.Select((item, index) => (item, index)))
            doctor.PortfolioItems.Add(new PortfolioItem
            {
                FkDoctorId = doctor.Id,
                ItemType = (int)item.ItemType,
                Content = PortfolioContent.Write(item),
                SortOrder = index
            });
    }
}
