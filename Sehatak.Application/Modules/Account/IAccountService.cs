using Sehatak.Application.Modules.Files;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Application.Modules.Account;

/// <summary>What the patients have to pay, what they paid and what is left.</summary>
public interface IAccountService
{
    Task<AccountDayDetailsModel> GetDayAsync(int doctorId, DateOnly day);

    /// <summary>The totals of each day of a month that has any money.</summary>
    Task<List<AccountDayModel>> GetMonthAsync(int doctorId, int year, int month);

    Task<AccountDebtModel> GetDebtAsync(int doctorId);
    Task<PaginatedResult<PatientBalanceModel>> GetBalancesAsync(int doctorId, PagingAndSortingParams paging, AccountFilterParams filter);
    Task<PatientAccountModel> GetPatientAccountAsync(int doctorId, int patientId);
    Task<List<string>> GetTitlesAsync(int doctorId);

    Task AddChargeAsync(int doctorId, SaveChargeModel model);
    Task UpdateChargeAsync(int doctorId, int chargeId, SaveChargeModel model);

    /// <summary>Only a charge without payments can be deleted.</summary>
    Task DeleteChargeAsync(int doctorId, int chargeId);

    Task AddPaymentAsync(int doctorId, int chargeId, SavePaymentModel model);
    Task DeletePaymentAsync(int doctorId, int paymentId);
    Task<StoredFile?> OpenAttachmentAsync(int doctorId, int paymentId);
}
