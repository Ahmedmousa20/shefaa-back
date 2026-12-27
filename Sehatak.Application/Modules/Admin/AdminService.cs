using Microsoft.EntityFrameworkCore;
using Sehatak.Application.Common;
using Sehatak.Core.Enums;
using Sehatak.Core.Exceptions;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models.Admin;
using Sehatak.Core.Models.SharedModels.Response;
using Sehatak.Infrastructure.Repository;

namespace Sehatak.Application.Modules.Admin;

/// <summary>
/// Platform administration across all doctors. Only for endpoints restricted to the Admin role,
/// where ApplicationDbContext doesn't apply the per-doctor filters.
/// </summary>
public class AdminService : IAdminService
{
    private readonly IGenericRepository<Core.Entities.Doctor> _doctorRepo;
    private readonly IGenericRepository<Core.Entities.Subscription> _subscriptionRepo;

    public AdminService(
        IGenericRepository<Core.Entities.Doctor> doctorRepo,
        IGenericRepository<Core.Entities.Subscription> subscriptionRepo)
    {
        _doctorRepo = doctorRepo;
        _subscriptionRepo = subscriptionRepo;
    }

    public async Task<PaginatedResult<AdminDoctorModel>> GetDoctorsAsync(
        PagingAndSortingParams paging, AdminDoctorFilterParams filter)
    {
        var query = _doctorRepo.GetAll().AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var search = filter.Search.Trim().ToLower();
            query = query.Where(d => d.DisplayName.ToLower().Contains(search)
                || d.Email.ToLower().Contains(search)
                || d.Whatsapp.Contains(search));
        }

        if (filter.FkSpecialtyId != null)
            query = query.Where(d => d.FkSpecialtyId == filter.FkSpecialtyId);

        if (filter.IsActive != null)
            query = query.Where(d => d.IsActive == filter.IsActive);

        return await query
            .OrderByDescending(d => d.Id)
            .Select(d => new AdminDoctorModel
            {
                Id = d.Id,
                DisplayName = d.DisplayName,
                Email = d.Email,
                Mobile = d.Whatsapp,
                Slug = d.Slug,
                FkSpecialtyId = d.FkSpecialtyId,
                SpecialtyName = d.Specialty!.Name,
                SpecialtyNameAr = d.Specialty.NameAr,
                BranchesCount = d.Branches.Count,
                IsActive = d.IsActive,
                CreationDate = d.CreationDate
            })
            .ToPaginatedResultAsync(paging);
    }

    public async Task SetDoctorActiveAsync(int doctorId, bool isActive)
    {
        var doctor = await _doctorRepo.GetByIdAsync(doctorId)
            ?? throw new NotFoundException("Doctor", doctorId);

        doctor.IsActive = isActive;
        await _doctorRepo.SaveChangesAsync();
    }

    public async Task<PaginatedResult<AdminSubscriptionModel>> GetSubscriptionsAsync(
        PagingAndSortingParams paging, AdminSubscriptionFilterParams filter)
    {
        var query = _subscriptionRepo.GetAll().AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var search = filter.Search.Trim().ToLower();
            query = query.Where(s => s.Doctor!.DisplayName.ToLower().Contains(search)
                || s.Doctor.Email.ToLower().Contains(search));
        }

        if (filter.Status != null)
            query = query.Where(s => s.Status == (int)filter.Status);

        return await query
            // Receipts waiting for a decision come first
            .OrderByDescending(s => s.Status == (int)SubscriptionStatus.PendingReview)
            .ThenByDescending(s => s.Id)
            .Select(s => new AdminSubscriptionModel
            {
                Id = s.Id,
                FkDoctorId = s.FkDoctorId,
                DoctorName = s.Doctor!.DisplayName,
                DoctorEmail = s.Doctor.Email,
                Plan = (SubscriptionPlan)s.Plan,
                BillingCycle = (BillingCycle)s.BillingCycle,
                Status = (SubscriptionStatus)s.Status,
                HasReceipt = s.ReceiptImageUrl != null,
                RequestedPlan = (SubscriptionPlan?)s.RequestedPlan,
                RequestedBillingCycle = (BillingCycle?)s.RequestedBillingCycle,
                PaymentMethod = s.PaymentMethod,
                ActivatedAt = s.ActivatedAt,
                ExpiresAt = s.ExpiresAt
            })
            .ToPaginatedResultAsync(paging);
    }

    public async Task ActivateSubscriptionAsync(int subscriptionId, ActivateSubscriptionModel model)
    {
        var plan = model.Plan!.Value;
        var billingCycle = model.BillingCycle!.Value;

        if (plan == SubscriptionPlan.Trial || !Enum.IsDefined(plan) || !Enum.IsDefined(billingCycle))
            throw new BusinessValidationException("Choose a paid plan and a billing cycle.");

        var subscription = await GetSubscriptionAsync(subscriptionId);
        var now = DateTime.UtcNow;

        // Renewing the same plan early adds to the time already paid for
        var start = subscription.Plan == (int)plan && subscription.ExpiresAt > now
            ? subscription.ExpiresAt.Value
            : now;

        subscription.Plan = (int)plan;
        subscription.BillingCycle = (int)billingCycle;
        subscription.Status = (int)SubscriptionStatus.Active;
        subscription.ActivatedAt = now;
        subscription.ReceiptRejectedAt = null;
        subscription.RequestedPlan = null;
        subscription.RequestedBillingCycle = null;
        subscription.ExpiresAt = billingCycle == BillingCycle.Annual ? start.AddYears(1) : start.AddMonths(1);

        await _subscriptionRepo.SaveChangesAsync();
    }

    public async Task RejectReceiptAsync(int subscriptionId)
    {
        var subscription = await GetSubscriptionAsync(subscriptionId);

        if (subscription.Status != (int)SubscriptionStatus.PendingReview)
            throw new BusinessValidationException("Only a subscription under review can be rejected.");

        // Back to what the doctor had before uploading the receipt
        var status = subscription.ExpiresAt <= DateTime.UtcNow ? SubscriptionStatus.Expired
            : subscription.Plan == (int)SubscriptionPlan.Trial ? SubscriptionStatus.Trial
            : SubscriptionStatus.Active;

        subscription.Status = (int)status;
        subscription.ReceiptRejectedAt = DateTime.UtcNow;
        subscription.RequestedPlan = null;
        subscription.RequestedBillingCycle = null;
        await _subscriptionRepo.SaveChangesAsync();
    }

    public async Task<string?> GetReceiptUrlAsync(int subscriptionId) =>
        (await GetSubscriptionAsync(subscriptionId)).ReceiptImageUrl;

    private async Task<Core.Entities.Subscription> GetSubscriptionAsync(int id) =>
        await _subscriptionRepo.GetByIdAsync(id) ?? throw new NotFoundException("Subscription", id);
}
