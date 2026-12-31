using AutoMapper;
using Sehatak.Core.Entities;
using Sehatak.Core.Entities.Lookup;
using Sehatak.Core.Models;
using Sehatak.Core.Models.Admin;
using Sehatak.Core.Models.Public;
using Sehatak.Application.Modules.PageConfig;

namespace Sehatak.Application.Mapping;

public class MappingProfile : Profile
{
    public MappingProfile()
    {
        // ── Value conversions (entities store DateOnly/TimeOnly, models use DateTime/TimeSpan) ──
        CreateMap<DateOnly, DateTime>().ConvertUsing(d => d.ToDateTime(TimeOnly.MinValue));
        CreateMap<DateTime, DateOnly>().ConvertUsing(d => DateOnly.FromDateTime(d));
        CreateMap<TimeOnly, TimeSpan>().ConvertUsing(t => t.ToTimeSpan());
        CreateMap<TimeSpan, TimeOnly>().ConvertUsing(t => TimeOnly.FromTimeSpan(t));

        // ── Lookups ──
        CreateMap<Specialty, SpecialtyModel>().ReverseMap();
        CreateMap<City, CityModel>().ReverseMap();
        CreateMap<Governorate, GovernorateModel>();

        // ── Doctor ──
        CreateMap<Doctor, DoctorModel>()
            .ForMember(d => d.SpecialtyName, opt => opt.MapFrom(s => s.Specialty != null ? s.Specialty.Name : null))
            .ForMember(d => d.SpecialtyNameAr, opt => opt.MapFrom(s => s.Specialty != null ? s.Specialty.NameAr : null))
            .ForMember(d => d.Qualifications, opt => opt.MapFrom(s =>
                s.Qualifications != null ? s.Qualifications.OrderBy(q => q.SortOrder).Select(q => q.Title).ToList() : new List<string>()))
            .ForMember(d => d.Services, opt => opt.MapFrom(s =>
                s.Services != null ? s.Services.OrderBy(sv => sv.SortOrder).Select(sv => sv.Name).ToList() : new List<string>()));
        CreateMap<DoctorModel, Doctor>()
            .ForMember(d => d.PasswordHash, opt => opt.Ignore())
            .ForMember(d => d.PasswordChangedAt, opt => opt.Ignore())
            // Set by sign-up, the admin or their own endpoints, never by a profile update
            .ForMember(d => d.IsActive, opt => opt.Ignore())
            .ForMember(d => d.TrialEndDate, opt => opt.Ignore())
            .ForMember(d => d.Slug, opt => opt.Ignore())
            .ForMember(d => d.Email, opt => opt.Ignore())
            .ForMember(d => d.PhotoUrl, opt => opt.Ignore())
            .ForMember(d => d.CreationDate, opt => opt.Ignore())
            .ForMember(d => d.Specialty, opt => opt.Ignore())
            .ForMember(d => d.Qualifications, opt => opt.Ignore())
            .ForMember(d => d.Services, opt => opt.Ignore());

        // ── Branch ──
        CreateMap<Branch, BranchModel>()
            .ForMember(d => d.CityName, opt => opt.MapFrom(s => s.City != null ? s.City.Name : null))
            .ForMember(d => d.CityNameAr, opt => opt.MapFrom(s => s.City != null ? s.City.NameAr : null))
            .ForMember(d => d.TodayBookingsCount, opt => opt.Ignore())
            .ForMember(d => d.WorkingDays, opt => opt.MapFrom(s => s.WorkingDays));
        CreateMap<BranchModel, Branch>()
            .ForMember(d => d.City, opt => opt.Ignore())
            .ForMember(d => d.Doctor, opt => opt.Ignore())
            .ForMember(d => d.WorkingDays, opt => opt.Ignore());

        // ── WorkingDay ──
        CreateMap<WorkingDay, WorkingDayModel>().ReverseMap();

        // ── Patient ──
        CreateMap<Patient, PatientModel>()
            .ForMember(d => d.VisitsCount, opt => opt.Ignore())
            .ForMember(d => d.LastBookingDate, opt => opt.Ignore())
            .ForMember(d => d.ChronicDiseases, opt => opt.MapFrom(s =>
                s.ChronicDiseases != null ? s.ChronicDiseases.Select(cd => cd.DiseaseName).ToList() : new List<string>()));
        CreateMap<PatientModel, Patient>()
            .ForMember(d => d.PatientCode, opt => opt.Ignore())
            .ForMember(d => d.WhatsappOptIn, opt => opt.Ignore())
            .ForMember(d => d.ChronicDiseases, opt => opt.Ignore())
            .ForMember(d => d.Doctor, opt => opt.Ignore());

        // ── Appointment ──
        CreateMap<Appointment, AppointmentModel>()
            .ForMember(d => d.PaymentAttachment, opt => opt.Ignore())
            .ForMember(d => d.HasPaymentAttachment, opt => opt.MapFrom(s => s.PaymentAttachment != null))
            .ForMember(d => d.PatientName, opt => opt.MapFrom(s => s.Patient != null ? s.Patient.Name : s.BookedName))
            .ForMember(d => d.PatientMobile, opt => opt.MapFrom(s => s.Patient != null ? s.Patient.Mobile : s.BookedMobile))
            .ForMember(d => d.BranchName, opt => opt.MapFrom(s => s.Branch != null ? s.Branch.Name : null));
        CreateMap<AppointmentModel, Appointment>()
            .ForMember(d => d.Patient, opt => opt.Ignore())
            .ForMember(d => d.Branch, opt => opt.Ignore())
            .ForMember(d => d.Doctor, opt => opt.Ignore())
            .ForMember(d => d.FkSourceAppointmentId, opt => opt.Ignore())
            .ForMember(d => d.FeePaidOn, opt => opt.Ignore())
            .ForMember(d => d.PaymentAttachment, opt => opt.Ignore())
            .ForMember(d => d.SourceAppointment, opt => opt.Ignore())
            .ForMember(d => d.FollowUps, opt => opt.Ignore());

        // ── Visit ──
        CreateMap<Visit, VisitModel>()
            .ForMember(d => d.Prescription, opt => opt.MapFrom(s => s.Prescriptions.OrderByDescending(p => p.Id).FirstOrDefault()))
            .ForMember(d => d.Requests, opt => opt.MapFrom(s => s.Requests.OrderBy(r => r.SortOrder)))
            .ForMember(d => d.FollowUp, opt => opt.MapFrom(s => s.Appointment != null ? s.Appointment.FollowUps.FirstOrDefault() : null))
            .ForMember(d => d.VisitType, opt => opt.MapFrom(s => s.Appointment != null ? s.Appointment.VisitType : 0))
            .ForMember(d => d.PatientName, opt => opt.MapFrom(s => s.Patient != null ? s.Patient.Name : null))
            .ForMember(d => d.PatientCode, opt => opt.MapFrom(s => s.Patient != null ? s.Patient.PatientCode : null))
            .ForMember(d => d.DoctorName, opt => opt.MapFrom(s => s.Doctor != null ? s.Doctor.DisplayName : null))
            .ForMember(d => d.BranchName, opt => opt.MapFrom(s => s.Appointment != null && s.Appointment.Branch != null ? s.Appointment.Branch.Name : null))
            .ForMember(d => d.BranchAddress, opt => opt.MapFrom(s => s.Appointment != null && s.Appointment.Branch != null ? s.Appointment.Branch.Address : null));

        // ── Prescription ──
        CreateMap<Prescription, PrescriptionModel>()
            .ForMember(d => d.Items, opt => opt.MapFrom(s => s.Items.OrderBy(i => i.SortOrder)))
            .ForMember(d => d.ChangesCount, opt => opt.MapFrom(s => s.Changes.Count));
        CreateMap<PrescriptionItem, PrescriptionItemModel>()
            .ForMember(d => d.DrugName, opt => opt.MapFrom(s => s.DrugNameSnapshot))
            .ForMember(d => d.Form, opt => opt.MapFrom(s => s.Drug != null ? s.Drug.Form : 0));
        CreateMap<VisitRequest, VisitRequestModel>();

        // ── Documents ──
        CreateMap<MedicalDocument, MedicalDocumentModel>()
            .ForMember(d => d.AssistantName, opt => opt.MapFrom(s => s.Assistant != null ? s.Assistant.Name : null));

        // ── Drugs ──
        CreateMap<Drug, DrugModel>();
        CreateMap<DrugImport, DrugImportModel>()
            .ForMember(d => d.Errors, opt => opt.Ignore());

        // ── Assistant ──
        CreateMap<Assistant, AssistantModel>()
            .ForMember(d => d.Password, opt => opt.Ignore());
        CreateMap<AssistantModel, Assistant>()
            .ForMember(d => d.PasswordHash, opt => opt.Ignore())
            .ForMember(d => d.PasswordChangedAt, opt => opt.Ignore())
            .ForMember(d => d.Doctor, opt => opt.Ignore());

        // ── Subscription ──
        CreateMap<Subscription, SubscriptionModel>()
            .ForMember(d => d.HasReceipt, opt => opt.MapFrom(s => s.ReceiptImageUrl != null))
            .ForMember(d => d.RequestedPlanName, opt => opt.Ignore())
            .ForMember(d => d.RequestedPlanNameAr, opt => opt.Ignore());
        CreateMap<SubscriptionModel, Subscription>();
        CreateMap<SubscriptionPlanEntity, SubscriptionPlanModel>();
        CreateMap<SubscriptionPlanEntity, AdminPlanModel>()
            .ForMember(d => d.DoctorsCount, opt => opt.Ignore());

        // ── WhatsApp ──
        CreateMap<WhatsAppMessage, WhatsAppMessageModel>().ReverseMap()
            .ForMember(d => d.Patient, opt => opt.Ignore())
            .ForMember(d => d.Doctor, opt => opt.Ignore());
        CreateMap<WhatsAppAccount, WhatsAppAccountModel>();

        // ── Referral ──
        CreateMap<Referral, ReferralModel>().ReverseMap();

        // ── Portfolio ──
        CreateMap<PortfolioItem, PortfolioItemModel>().ReverseMap();

        // ── Page Config ──
        CreateMap<PageSection, PageSectionModel>().ReverseMap();
        CreateMap<PageText, PageTextModel>().ReverseMap();

        CreateMap<PublicDoctorProfileModel, PageContentModel>();
        CreateMap<PublicPageSectionModel, PageContentSectionModel>();
        CreateMap<PublicPageTextModel, PageContentTextModel>();

        // ── Doctor Settings ──
        CreateMap<DoctorSetting, DoctorSettingModel>().ReverseMap();

        // ── Public Profile (read-only, flatten) ──
        CreateMap<Doctor, PublicDoctorProfileModel>()
            .ForMember(d => d.SpecialtyName, opt => opt.MapFrom(s => s.Specialty != null ? s.Specialty.Name : null))
            .ForMember(d => d.SpecialtyNameAr, opt => opt.MapFrom(s => s.Specialty != null ? s.Specialty.NameAr : null))
            .ForMember(d => d.Branches, opt => opt.MapFrom(s => s.Branches.Where(b => b.IsActive).OrderBy(b => b.Id)))
            .ForMember(d => d.BranchesCount, opt => opt.MapFrom(s => s.Branches.Count(b => b.IsActive)))
            .ForMember(d => d.Qualifications, opt => opt.MapFrom(s =>
                s.Qualifications != null ? s.Qualifications.OrderBy(q => q.SortOrder).Select(q => q.Title).ToList() : new List<string>()))
            .ForMember(d => d.Services, opt => opt.MapFrom(s =>
                s.Services != null ? s.Services.OrderBy(sv => sv.SortOrder).Select(sv => sv.Name).ToList() : new List<string>()))
            .ForMember(d => d.PageSections, opt => opt.MapFrom(s => s.PageSections.OrderBy(p => p.SortOrder)))
            .ForMember(d => d.PageTextAr, opt => opt.MapFrom(s =>
                s.PageTexts != null ? s.PageTexts.FirstOrDefault(pt => pt.Language == "ar") : null))
            .ForMember(d => d.PageTextEn, opt => opt.MapFrom(s =>
                s.PageTexts != null ? s.PageTexts.FirstOrDefault(pt => pt.Language == "en") : null))
            .ForMember(d => d.PortfolioItems, opt => opt.MapFrom(s =>
                s.PortfolioItems.Where(pi => pi.IsPublished).OrderBy(pi => pi.ItemType).ThenBy(pi => pi.SortOrder)));

        CreateMap<Branch, PublicBranchModel>()
            .ForMember(d => d.CityName, opt => opt.MapFrom(s => s.City != null ? s.City.Name : null))
            .ForMember(d => d.CityNameAr, opt => opt.MapFrom(s => s.City != null ? s.City.NameAr : null))
            .ForMember(d => d.ActiveDaysCount, opt => opt.MapFrom(s => s.WorkingDays.Count(w => w.IsActive)))
            .ForMember(d => d.WorkingDays, opt => opt.MapFrom(s => s.WorkingDays.OrderBy(w => w.DayOfWeek)));

        CreateMap<WorkingDay, PublicWorkingDayModel>();
        CreateMap<PortfolioItem, PortfolioEntryModel>().ConvertUsing(item => PortfolioContent.Read(item));
        CreateMap<PageSection, PublicPageSectionModel>();
        CreateMap<PageText, PublicPageTextModel>();
    }
}
