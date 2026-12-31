using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Sehatak.Application.Mapping;
using Sehatak.Application.Modules.Account;
using Sehatak.Application.Modules.Admin;
using Sehatak.Application.Modules.Appointment;
using Sehatak.Application.Modules.Assistant;
using Sehatak.Application.Modules.Auth;
using Sehatak.Application.Modules.Branch;
using Sehatak.Application.Modules.Dashboard;
using Sehatak.Application.Modules.Demo;
using Sehatak.Application.Modules.Doctor;
using Sehatak.Application.Modules.Drug;
using Sehatak.Application.Modules.Files;
using Sehatak.Application.Modules.HumanCheck;
using Sehatak.Application.Modules.Lookup;
using Sehatak.Application.Modules.PageConfig;
using Sehatak.Application.Modules.MedicalDocument;
using Sehatak.Application.Constants;
using Sehatak.Application.Modules.Patient;
using Sehatak.Application.Modules.Portfolio;
using Sehatak.Application.Modules.PatientLink;
using Sehatak.Application.Modules.Prescription;
using Sehatak.Application.Modules.Referral;
using Sehatak.Application.Modules.Setting;
using Sehatak.Application.Modules.SharedRecord;
using Sehatak.Application.Modules.Slug;
using Sehatak.Application.Modules.Subscription;
using Sehatak.Application.Modules.Unit;
using Sehatak.Application.Modules.Visit;
using Sehatak.Application.Modules.Automation;
using Sehatak.Application.Modules.WhatsApp;
using Sehatak.Infrastructure.Persistence;
using Sehatak.Infrastructure.Repository;
using Sehatak.Infrastructure.UnitOfWork;

namespace Sehatak.Application.DependencyInjection;

public static class DependencyInjection
{
    public static IServiceCollection AddSehatakServices(this IServiceCollection services, IConfiguration configuration)
    {
        // ── Database ──
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(connectionString));

        // ── Generic registrations ──
        services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
        services.AddScoped<IAppointmentRepository, AppointmentRepository>();
        services.AddScoped<IDashboardRepository, DashboardRepository>();
        services.AddScoped<IPatientRepository, PatientRepository>();
        services.AddScoped<IAccountRepository, AccountRepository>();
        services.AddScoped<IDoctorRepository, DoctorRepository>();
        services.AddScoped<IVisitRepository, VisitRepository>();
        services.AddScoped<ISharedRecordRepository, SharedRecordRepository>();
        services.AddScoped<IDrugRepository, DrugRepository>();
        services.AddScoped<IWhatsAppMessageRepository, WhatsAppMessageRepository>();
        services.AddScoped<IWhatsAppAccountRepository, WhatsAppAccountRepository>();
        services.AddScoped<IAutomationRuleRepository, AutomationRuleRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // ── AutoMapper ──
        services.AddAutoMapper(typeof(MappingProfile));

        services.AddSingleton(LimitOptions.From(configuration));

        // ── Auth ──
        services.AddSingleton<SignInGuard>();
        services.AddScoped<IAuthService, AuthService>();
        AddHumanCheck(services, configuration);

        // ── Domain Services ──
        services.AddScoped<IDoctorService, DoctorService>();
        services.AddScoped<IBranchService, BranchService>();
        services.AddScoped<IPatientService, PatientService>();
        services.AddScoped<IAppointmentService, AppointmentService>();
        services.AddScoped<IVisitService, VisitService>();
        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<IPrescriptionService, PrescriptionService>();
        AddDrugs(services, configuration);
        services.AddScoped<IAssistantService, AssistantService>();
        services.AddScoped<ISubscriptionService, SubscriptionService>();
        services.AddScoped<IWhatsAppService, WhatsAppService>();
        services.AddScoped<IAutomationRuleService, AutomationRuleService>();
        AddWhatsApp(services, configuration);
        services.AddScoped<IReferralService, ReferralService>();
        services.AddScoped<IPortfolioItemService, PortfolioItemService>();
        services.AddScoped<IPageSectionService, PageSectionService>();
        services.AddScoped<IPageTextService, PageTextService>();
        services.AddScoped<IPublicPageService, PublicPageService>();
        services.AddScoped<IPageEditorService, PageEditorService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<ISlugService, SlugService>();
        services.AddScoped<IDoctorSettingService, DoctorSettingService>();
        AddFiles(services, configuration);
        services.AddScoped<IPatientLinkService, PatientLinkService>();
        services.AddScoped<ISharedRecordService, SharedRecordService>();
        services.AddScoped<IMedicalDocumentService, MedicalDocumentService>();
        services.AddScoped<IClinicFileService, ClinicFileService>();
        services.AddScoped<IPaymentAttachmentService, PaymentAttachmentService>();

        // ── Lookup Services ──
        services.AddScoped<ICityService, CityService>();
        services.AddScoped<ISpecialtyService, SpecialtyService>();

        // ── Platform administration ──
        services.AddScoped<IAdminService, AdminService>();
        services.AddScoped<IAdminPlanService, AdminPlanService>();
        services.AddScoped<IDemoRequestService, DemoRequestService>();

        // ── Unit (Service Aggregator) ──
        services.AddScoped<IUnit, Unit>();

        return services;
    }

    private static void AddHumanCheck(IServiceCollection services, IConfiguration configuration)
    {
        var options = configuration.GetSection("Turnstile").Get<TurnstileOptions>() ?? new TurnstileOptions();
        if (!options.IsEmpty && !options.IsComplete)
            throw new InvalidOperationException("Fill in both keys of the Turnstile section, or leave both empty to turn the check off.");
        services.AddSingleton(options);
        services.AddHttpClient<HumanCheckService>(client => client.Timeout = TimeSpan.FromSeconds(5));
    }

    private static void AddFiles(IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<IFileStorageService, FileStorageService>();
        services.AddSingleton<LocalFileStore>();

        var options = configuration.GetSection("CloudStorage").Get<CloudStorageOptions>() ?? new CloudStorageOptions();
        if (options.IsEmpty)
        {
            services.AddSingleton<IFileStore>(provider => provider.GetRequiredService<LocalFileStore>());
            return;
        }

        if (!options.IsComplete)
            throw new InvalidOperationException("Fill in all of the CloudStorage section, or leave all of it empty to use the folders of this server.");
        services.AddSingleton(options);
        services.AddSingleton<IFileStore, CloudFileStore>();
        services.AddSingleton<LocalFilesCopier>();
    }

    private static void AddDrugs(IServiceCollection services, IConfiguration configuration)
    {
        var options = configuration.GetSection("Drugs").Get<DrugSourceOptions>() ?? new DrugSourceOptions();
        services.AddSingleton(options);
        services.AddScoped<IDrugService, DrugService>();
        services.AddScoped<IDrugImportService, DrugImportService>();
        services.AddHttpClient(DrugImportService.HttpClientName, client => client.Timeout = TimeSpan.FromMinutes(2));

        if (options.HasSource)
            services.AddHostedService<DrugSyncBackgroundService>();
    }

    private static void AddWhatsApp(IServiceCollection services, IConfiguration configuration)
    {
        var options = configuration.GetSection("WhatsApp").Get<WhatsAppOptions>() ?? new WhatsAppOptions();
        services.AddSingleton(options);
        services.AddSingleton<WhatsAppSecrets>();
        services.AddScoped<IWhatsAppAccountService, WhatsAppAccountService>();
        services.AddScoped<IWhatsAppWebhookService, WhatsAppWebhookService>();
        services.AddHttpClient<MetaApi>(client => client.Timeout = TimeSpan.FromSeconds(20))
            // Its log lines have the addresses, with the ids of the numbers and the codes of the linking
            .RemoveAllLoggers();

        if (!options.IsComplete)
        {
            services.AddSingleton<IWhatsAppSender, NotConnectedWhatsAppSender>();
            return;
        }

        services.AddTransient<IWhatsAppSender, MetaWhatsAppSender>();
        services.AddScoped<IWhatsAppNotifier, WhatsAppNotifier>();
        services.AddHostedService<WhatsAppBackgroundService>();
    }
}
