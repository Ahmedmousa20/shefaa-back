using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Sehatak.Core.Entities;
using Sehatak.Core.Entities.Base;
using Sehatak.Core.Entities.Lookup;
using Sehatak.Core.Enums;
using Sehatak.Core.Exceptions;
using Sehatak.Infrastructure.Persistence.Configuration;

namespace Sehatak.Infrastructure.Persistence;

public class ApplicationDbContext(
    DbContextOptions<ApplicationDbContext> options,
    IHttpContextAccessor httpContextAccessor) : DbContext(options)
{
    #region Lookup

    public DbSet<Specialty> Specialties => Set<Specialty>();
    public DbSet<City> Cities => Set<City>();
    public DbSet<Governorate> Governorates => Set<Governorate>();

    #endregion

    public DbSet<SubscriptionPlanEntity> SubscriptionPlans => Set<SubscriptionPlanEntity>();

    #region Doctor

    public DbSet<Doctor> Doctors => Set<Doctor>();
    public DbSet<DoctorQualification> DoctorQualifications => Set<DoctorQualification>();
    public DbSet<DoctorServiceEntity> DoctorServiceEntities => Set<DoctorServiceEntity>();

    #endregion

    #region Branch

    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<WorkingDay> WorkingDays => Set<WorkingDay>();

    #endregion

    #region Patient

    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<PatientChronicDisease> PatientChronicDiseases => Set<PatientChronicDisease>();

    #endregion

    #region Appointments & Visits

    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<Visit> Visits => Set<Visit>();
    public DbSet<Prescription> Prescriptions => Set<Prescription>();
    public DbSet<PrescriptionItem> PrescriptionItems => Set<PrescriptionItem>();
    public DbSet<PrescriptionChange> PrescriptionChanges => Set<PrescriptionChange>();
    public DbSet<VisitRequest> VisitRequests => Set<VisitRequest>();
    public DbSet<MedicalDocument> MedicalDocuments => Set<MedicalDocument>();
    public DbSet<SharedRecordLink> SharedRecordLinks => Set<SharedRecordLink>();
    public DbSet<PatientLink> PatientLinks => Set<PatientLink>();
    public DbSet<SharedRecordView> SharedRecordViews => Set<SharedRecordView>();
    public DbSet<Drug> Drugs => Set<Drug>();
    public DbSet<DrugImport> DrugImports => Set<DrugImport>();

    #endregion

    #region Accounts

    public DbSet<PatientCharge> PatientCharges => Set<PatientCharge>();
    public DbSet<ChargePayment> ChargePayments => Set<ChargePayment>();

    #endregion

    #region Team & Subscription

    public DbSet<Assistant> Assistants => Set<Assistant>();
    public DbSet<Subscription> Subscriptions => Set<Subscription>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    #endregion

    #region Communication

    public DbSet<WhatsAppMessage> WhatsAppMessages => Set<WhatsAppMessage>();
    public DbSet<WhatsAppAccount> WhatsAppAccounts => Set<WhatsAppAccount>();
    public DbSet<WhatsAppTemplate> WhatsAppTemplates => Set<WhatsAppTemplate>();
    public DbSet<AutomationRule> AutomationRules => Set<AutomationRule>();
    public DbSet<Referral> Referrals => Set<Referral>();

    #endregion

    #region Public Page

    public DbSet<PortfolioItem> PortfolioItems => Set<PortfolioItem>();
    public DbSet<PageSection> PageSections => Set<PageSection>();
    public DbSet<PageText> PageTexts => Set<PageText>();
    public DbSet<PageDraft> PageDrafts => Set<PageDraft>();

    #endregion

    #region Company

    public DbSet<DemoRequest> DemoRequests => Set<DemoRequest>();

    #endregion

    #region Settings

    public DbSet<DoctorSetting> DoctorSettings => Set<DoctorSetting>();

    #endregion

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Lets a search find any part of a drug name through an index
        modelBuilder.HasPostgresExtension("pg_trgm");

        // Apply all IEntityTypeConfiguration implementations
        modelBuilder.ApplyConfiguration(new DoctorConfiguration());
        modelBuilder.ApplyConfiguration(new BranchConfiguration());
        modelBuilder.ApplyConfiguration(new AppointmentConfiguration());
        modelBuilder.ApplyConfiguration(new PatientConfiguration());
        modelBuilder.ApplyConfiguration(new WorkingDayConfiguration());
        modelBuilder.ApplyConfiguration(new WhatsAppMessageConfiguration());
        modelBuilder.ApplyConfiguration(new WhatsAppAccountConfiguration());
        modelBuilder.ApplyConfiguration(new WhatsAppTemplateConfiguration());
        modelBuilder.ApplyConfiguration(new AutomationRuleConfiguration());
        modelBuilder.ApplyConfiguration(new PageSectionConfiguration());
        modelBuilder.ApplyConfiguration(new PageTextConfiguration());
        modelBuilder.ApplyConfiguration(new PageDraftConfiguration());
        modelBuilder.ApplyConfiguration(new DoctorSettingConfiguration());
        modelBuilder.ApplyConfiguration(new RefreshTokenConfiguration());
        modelBuilder.ApplyConfiguration(new SubscriptionPlanConfiguration());
        modelBuilder.ApplyConfiguration(new DrugConfiguration());
        modelBuilder.ApplyConfiguration(new PrescriptionItemConfiguration());
        modelBuilder.ApplyConfiguration(new PatientChargeConfiguration());
        modelBuilder.ApplyConfiguration(new ChargePaymentConfiguration());
        modelBuilder.ApplyConfiguration(new MedicalDocumentConfiguration());
        modelBuilder.ApplyConfiguration(new PatientLinkConfiguration());
        modelBuilder.ApplyConfiguration(new SharedRecordLinkConfiguration());
        modelBuilder.ApplyConfiguration(new SharedRecordViewConfiguration());

        // Lookup schema
        modelBuilder.Entity<Specialty>().ToTable("specialties", "lookup");
        modelBuilder.Entity<City>().ToTable("cities", "lookup");
        modelBuilder.Entity<Governorate>().ToTable("governorates", "lookup");
        modelBuilder.Entity<City>()
            .HasOne(c => c.Governorate)
            .WithMany(g => g.Cities)
            .HasForeignKey(c => c.FkGovernorateId)
            .OnDelete(DeleteBehavior.Restrict);

        // Tenant isolation: a signed-in doctor only reads and edits their own rows
        ApplyTenantFilters(modelBuilder);

        // Decimal precision for fee/money columns
        modelBuilder.Entity<Branch>(entity =>
        {
            entity.Property(e => e.ConsultationFee).HasPrecision(10, 2);
            entity.Property(e => e.FollowupFee).HasPrecision(10, 2);
        });

        modelBuilder.Entity<Appointment>(entity =>
        {
            entity.Property(e => e.FeeAmount).HasPrecision(10, 2);
        });

        // Apply snake_case naming convention for PostgreSQL
        // (replaces EFCore.NamingConventions which doesn't support EF 10 yet)
        foreach (var entity in modelBuilder.Model.GetEntityTypes())
        {
            // Table name: skip entities already configured with [Table] attribute
            var tableName = entity.GetTableName();
            if (tableName != null)
            {
                entity.SetTableName(ToSnakeCase(tableName));
            }

            // Column names
            foreach (var property in entity.GetProperties())
            {
                var columnName = property.GetColumnName(StoreObjectIdentifier.Table(
                    entity.GetTableName()!, entity.GetSchema()));
                property.SetColumnName(ToSnakeCase(property.GetColumnName()!));
            }

            // Foreign key names
            foreach (var key in entity.GetForeignKeys())
            {
                key.SetConstraintName(ToSnakeCase(key.GetConstraintName()!));
            }

            // Index names
            foreach (var index in entity.GetIndexes())
            {
                index.SetDatabaseName(ToSnakeCase(index.GetDatabaseName()!));
            }
        }
    }

    private void ApplyTenantFilters(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Doctor>().HasQueryFilter(d => CurrentDoctorId == null || d.Id == CurrentDoctorId);
        modelBuilder.Entity<Branch>().HasQueryFilter(e => CurrentDoctorId == null || e.FkDoctorId == CurrentDoctorId);
        modelBuilder.Entity<Patient>().HasQueryFilter(e => CurrentDoctorId == null || e.FkDoctorId == CurrentDoctorId);
        modelBuilder.Entity<Appointment>().HasQueryFilter(e => CurrentDoctorId == null || e.FkDoctorId == CurrentDoctorId);
        modelBuilder.Entity<Visit>().HasQueryFilter(e => CurrentDoctorId == null || e.FkDoctorId == CurrentDoctorId);
        modelBuilder.Entity<Prescription>().HasQueryFilter(e => CurrentDoctorId == null || e.FkDoctorId == CurrentDoctorId);
        modelBuilder.Entity<PatientCharge>().HasQueryFilter(e => CurrentDoctorId == null || e.FkDoctorId == CurrentDoctorId);
        modelBuilder.Entity<ChargePayment>().HasQueryFilter(e => CurrentDoctorId == null || e.Charge!.FkDoctorId == CurrentDoctorId);
        modelBuilder.Entity<Assistant>().HasQueryFilter(e => CurrentDoctorId == null || e.FkDoctorId == CurrentDoctorId);
        modelBuilder.Entity<Subscription>().HasQueryFilter(e => CurrentDoctorId == null || e.FkDoctorId == CurrentDoctorId);
        modelBuilder.Entity<RefreshToken>().HasQueryFilter(e => CurrentDoctorId == null || e.FkDoctorId == CurrentDoctorId);
        modelBuilder.Entity<WhatsAppMessage>().HasQueryFilter(e => CurrentDoctorId == null || e.FkDoctorId == CurrentDoctorId);
        modelBuilder.Entity<WhatsAppAccount>().HasQueryFilter(e => CurrentDoctorId == null || e.FkDoctorId == CurrentDoctorId);
        modelBuilder.Entity<WhatsAppTemplate>().HasQueryFilter(e => CurrentDoctorId == null || e.FkDoctorId == CurrentDoctorId);
        modelBuilder.Entity<AutomationRule>().HasQueryFilter(e => CurrentDoctorId == null || e.FkDoctorId == CurrentDoctorId);
        modelBuilder.Entity<PortfolioItem>().HasQueryFilter(e => CurrentDoctorId == null || e.FkDoctorId == CurrentDoctorId);
        modelBuilder.Entity<PageSection>().HasQueryFilter(e => CurrentDoctorId == null || e.FkDoctorId == CurrentDoctorId);
        modelBuilder.Entity<PageText>().HasQueryFilter(e => CurrentDoctorId == null || e.FkDoctorId == CurrentDoctorId);
        modelBuilder.Entity<PageDraft>().HasQueryFilter(e => CurrentDoctorId == null || e.FkDoctorId == CurrentDoctorId);
        modelBuilder.Entity<DoctorSetting>().HasQueryFilter(e => CurrentDoctorId == null || e.FkDoctorId == CurrentDoctorId);
        modelBuilder.Entity<DoctorQualification>().HasQueryFilter(e => CurrentDoctorId == null || e.FkDoctorId == CurrentDoctorId);
        modelBuilder.Entity<DoctorServiceEntity>().HasQueryFilter(e => CurrentDoctorId == null || e.FkDoctorId == CurrentDoctorId);
        modelBuilder.Entity<Referral>().HasQueryFilter(e => CurrentDoctorId == null || e.FkReferrerDoctorId == CurrentDoctorId);
        modelBuilder.Entity<WorkingDay>().HasQueryFilter(e => CurrentDoctorId == null || e.Branch!.FkDoctorId == CurrentDoctorId);
        modelBuilder.Entity<PatientChronicDisease>().HasQueryFilter(e => CurrentDoctorId == null || e.Patient!.FkDoctorId == CurrentDoctorId);
        modelBuilder.Entity<VisitRequest>().HasQueryFilter(e => CurrentDoctorId == null || e.Visit!.FkDoctorId == CurrentDoctorId);
        modelBuilder.Entity<PrescriptionItem>().HasQueryFilter(e => CurrentDoctorId == null || e.Prescription!.FkDoctorId == CurrentDoctorId);
        modelBuilder.Entity<PrescriptionChange>().HasQueryFilter(e => CurrentDoctorId == null || e.Prescription!.FkDoctorId == CurrentDoctorId);
        modelBuilder.Entity<MedicalDocument>().HasQueryFilter(e => e.DeletedAt == null && (CurrentDoctorId == null || e.FkDoctorId == CurrentDoctorId));
        modelBuilder.Entity<PatientLink>().HasQueryFilter(e => CurrentDoctorId == null || e.FkDoctorId == CurrentDoctorId);
        modelBuilder.Entity<SharedRecordLink>().HasQueryFilter(e => CurrentDoctorId == null || e.FkDoctorId == CurrentDoctorId);
        modelBuilder.Entity<SharedRecordView>().HasQueryFilter(e => CurrentDoctorId == null || e.FkDoctorId == CurrentDoctorId);
        // A doctor sees the shared drugs too, but only the admin changes them
        modelBuilder.Entity<Drug>().HasQueryFilter(e => CurrentDoctorId == null || e.FkDoctorId == null || e.FkDoctorId == CurrentDoctorId);
    }

    private static string ToSnakeCase(string input)
    {
        if (string.IsNullOrEmpty(input)) return input;
        // Insert underscore before uppercase letters, then lowercase everything
        var result = Regex.Replace(input, "([a-z0-9])([A-Z])", "$1_$2");
        result = Regex.Replace(result, "([A-Z])([A-Z][a-z])", "$1_$2");
        return result.ToLowerInvariant();
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();
        var now = DateTime.UtcNow;

        foreach (var entry in ChangeTracker.Entries<TransactionEntityBase>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.CreationDate = now;
                    entry.Entity.CreationUserId = userId;
                    break;

                case EntityState.Modified:
                    entry.Entity.LastUpdateDate = now;
                    entry.Entity.LastUpdateUserId = userId;
                    break;
            }
        }

        await EnforceTenantOwnershipAsync(cancellationToken);

        return await base.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Doctor whose data the request may touch. Null on anonymous endpoints (public pages, login,
    /// register), for the platform admin and outside a request, where rows aren't filtered.
    /// </summary>
    private int? CurrentDoctorId
    {
        get
        {
            var httpContext = httpContextAccessor.HttpContext;
            if (httpContext?.User.Identity?.IsAuthenticated != true)
                return null;

            if (httpContext.GetEndpoint()?.Metadata.GetMetadata<IAllowAnonymous>() != null)
                return null;

            // TenantResolutionMiddleware keeps the admin out of every endpoint that isn't for admins
            if (httpContext.User.IsInRole(nameof(UserRole.Admin)))
                return null;

            // A token without a doctor ID matches no rows
            return GetCurrentUserId() ?? 0;
        }
    }

    /// <summary>
    /// Keeps written rows owned by the signed-in doctor, whatever owner the request body names,
    /// and rejects references to another doctor's rows.
    /// </summary>
    private async Task EnforceTenantOwnershipAsync(CancellationToken cancellationToken)
    {
        var doctorId = CurrentDoctorId;
        if (doctorId == null) return;

        var changed = ChangeTracker.Entries()
            .Where(e => e.State is EntityState.Added or EntityState.Modified)
            .ToList();

        foreach (var entry in changed)
        {
            var owner = entry.Metadata.FindProperty("FkDoctorId")
                ?? entry.Metadata.FindProperty("FkReferrerDoctorId");
            if (owner != null)
                entry.Property(owner.Name).CurrentValue = doctorId.Value;

            if (entry.State == EntityState.Modified && entry.Metadata.FindProperty("CreationDate") != null)
                entry.Property("CreationDate").IsModified = false;

            foreach (var foreignKey in entry.Metadata.GetForeignKeys())
            {
                if (foreignKey.PrincipalEntityType.ClrType == typeof(Doctor)) continue;

                var reference = entry.Property(foreignKey.Properties[0].Name);
                if (reference.CurrentValue == null || reference.IsTemporary) continue;
                if (entry.State == EntityState.Modified && !reference.IsModified) continue;

                // FindAsync applies the tenant filters, so another doctor's row is "not found"
                var principal = await FindAsync(
                    foreignKey.PrincipalEntityType.ClrType, [reference.CurrentValue], cancellationToken);
                if (principal == null)
                    throw new NotFoundException(
                        foreignKey.PrincipalEntityType.ClrType.Name, reference.CurrentValue);
            }
        }
    }

    private int? GetCurrentUserId()
    {
        var userIdClaim = httpContextAccessor.HttpContext?.User
            .FindFirst("DoctorId")?.Value;

        return int.TryParse(userIdClaim, out var id) ? id : null;
    }
}
