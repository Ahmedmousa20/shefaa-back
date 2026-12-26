using Sehatak.Application.Modules.Appointment;
using Sehatak.Application.Modules.Assistant;
using Sehatak.Application.Modules.Branch;
using Sehatak.Application.Modules.Dashboard;
using Sehatak.Application.Modules.Doctor;
using Sehatak.Application.Modules.PageConfig;
using Sehatak.Application.Modules.Patient;
using Sehatak.Application.Modules.Portfolio;
using Sehatak.Application.Modules.Prescription;
using Sehatak.Application.Modules.Referral;
using Sehatak.Application.Modules.Slug;
using Sehatak.Application.Modules.Subscription;
using Sehatak.Application.Modules.Visit;
using Sehatak.Application.Modules.WhatsApp;

namespace Sehatak.Application.Modules.Unit;

public interface IUnit
{
    IDoctorService DoctorService { get; }
    IBranchService BranchService { get; }
    IPatientService PatientService { get; }
    IAppointmentService AppointmentService { get; }
    IVisitService VisitService { get; }
    IPrescriptionService PrescriptionService { get; }
    IAssistantService AssistantService { get; }
    ISubscriptionService SubscriptionService { get; }
    IWhatsAppService WhatsAppService { get; }
    IReferralService ReferralService { get; }
    IPortfolioItemService PortfolioItemService { get; }
    IPageSectionService PageSectionService { get; }
    IPageTextService PageTextService { get; }
    ISlugService SlugService { get; }
    IDashboardService DashboardService { get; }
}
