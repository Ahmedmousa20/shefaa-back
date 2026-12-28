using AutoMapper;
using Sehatak.Application.Modules.Appointment;
using Sehatak.Application.Modules.Setting;
using Sehatak.Application.Modules.WhatsApp;
using Sehatak.Core.Enums;
using Sehatak.Core.Exceptions;
using Sehatak.Core.Models;
using Sehatak.Core.Models.Public;
using Sehatak.Infrastructure.Repository;

namespace Sehatak.Application.Modules.PageConfig;

public class PublicPageService : IPublicPageService
{
    private readonly IDoctorRepository _doctorRepository;
    private readonly IGenericRepository<Core.Entities.Branch> _branchRepository;
    private readonly IAppointmentService _appointmentService;
    private readonly IDoctorSettingService _settingService;
    private readonly IWhatsAppAccountService _whatsAppAccounts;
    private readonly IMapper _mapper;

    public PublicPageService(
        IDoctorRepository doctorRepository,
        IGenericRepository<Core.Entities.Branch> branchRepository,
        IAppointmentService appointmentService,
        IDoctorSettingService settingService,
        IWhatsAppAccountService whatsAppAccounts,
        IMapper mapper)
    {
        _doctorRepository = doctorRepository;
        _branchRepository = branchRepository;
        _appointmentService = appointmentService;
        _settingService = settingService;
        _whatsAppAccounts = whatsAppAccounts;
        _mapper = mapper;
    }

    public async Task<PublicDoctorProfileModel> GetAsync(string slug) =>
        await ToModelAsync(await _doctorRepository.GetPageAsync(slug) ?? throw NotFound());

    public async Task<PublicDoctorProfileModel> ToModelAsync(Core.Entities.Doctor doctor)
    {
        var page = _mapper.Map<PublicDoctorProfileModel>(doctor);
        var settings = await _settingService.GetBookingSettingsAsync(doctor.Id);
        page.AutoConfirmOnline = settings.AutoConfirmOnline;
        page.BookingWindowDays = settings.BookingWindowDays;
        page.AcceptCash = settings.AcceptCash;
        page.AcceptElectronic = settings.AcceptElectronic;
        page.IsWhatsAppConnected = await _whatsAppAccounts.IsConnectedAsync(doctor.Id);
        return page;
    }

    public async Task<List<string>> GetSlotsAsync(string slug, int branchId, DateOnly date, VisitType visitType)
    {
        var doctor = await _doctorRepository.FirstOrDefaultAsync(d => d.Slug == slug && d.IsActive) ?? throw NotFound();
        return await _appointmentService.GetAvailableSlotsAsync(branchId, date, visitType, doctor.Id, isOnline: true);
    }

    public async Task<PublicBookingResultModel> BookAsync(PublicBookingModel model)
    {
        var branch = await _branchRepository.GetByIdAsync(model.BranchId) ?? throw NotFound();
        if (!await _doctorRepository.AnyAsync(d => d.Id == branch.FkDoctorId && d.IsActive)) throw NotFound();

        var booking = await _appointmentService.CreateBookingAsync(new AppointmentModel
        {
            FkBranchId = model.BranchId,
            PatientName = model.PatientName,
            PatientMobile = model.PatientMobile,
            AppointmentDate = model.AppointmentDate,
            TimeSlot = model.TimeSlot,
            VisitType = model.VisitType,
            BookingSource = BookingSource.Online,
            WhatsappOptIn = model.WhatsappOptIn
        }, branch.FkDoctorId, isOnline: true);

        return new PublicBookingResultModel
        {
            AppointmentDate = booking.AppointmentDate,
            TimeSlot = booking.TimeSlot,
            VisitType = booking.VisitType,
            Status = booking.Status,
            FeeAmount = booking.FeeAmount
        };
    }

    private static NotFoundException NotFound() => new("Doctor not found.");
}
