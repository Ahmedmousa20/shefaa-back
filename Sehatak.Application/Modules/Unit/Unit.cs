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

public class Unit : IUnit
{
    public IDoctorService DoctorService { get; }
    public IBranchService BranchService { get; }
    public IPatientService PatientService { get; }
    public IAppointmentService AppointmentService { get; }
    public IVisitService VisitService { get; }
    public IPrescriptionService PrescriptionService { get; }
    public IAssistantService AssistantService { get; }
    public ISubscriptionService SubscriptionService { get; }
    public IWhatsAppService WhatsAppService { get; }
    public IReferralService ReferralService { get; }
    public IPortfolioItemService PortfolioItemService { get; }
    public IPageSectionService PageSectionService { get; }
    public IPageTextService PageTextService { get; }
    public ISlugService SlugService { get; }
    public IDashboardService DashboardService { get; }

    public Unit(
        IDoctorService doctorService,
        IBranchService branchService,
        IPatientService patientService,
        IAppointmentService appointmentService,
        IVisitService visitService,
        IPrescriptionService prescriptionService,
        IAssistantService assistantService,
        ISubscriptionService subscriptionService,
        IWhatsAppService whatsAppService,
        IReferralService referralService,
        IPortfolioItemService portfolioItemService,
        IPageSectionService pageSectionService,
        IPageTextService pageTextService,
        ISlugService slugService,
        IDashboardService dashboardService)
    {
        DoctorService = doctorService;
        BranchService = branchService;
        PatientService = patientService;
        AppointmentService = appointmentService;
        VisitService = visitService;
        PrescriptionService = prescriptionService;
        AssistantService = assistantService;
        SubscriptionService = subscriptionService;
        WhatsAppService = whatsAppService;
        ReferralService = referralService;
        PortfolioItemService = portfolioItemService;
        PageSectionService = pageSectionService;
        PageTextService = pageTextService;
        SlugService = slugService;
        DashboardService = dashboardService;
    }
}
