using Sehatak.Core.Entities;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;

namespace Sehatak.Infrastructure.Repository;

/// <summary>
/// The money of the patients. Visit fees stay on their appointments and everything else is in
/// patient_charges, so each amount is stored once and the two are added together here.
/// </summary>
public interface IAccountRepository : IGenericRepository<PatientCharge>
{
    /// <summary>The totals of each day. Days without any money are left out.</summary>
    Task<List<AccountDayModel>> GetDaysAsync(int doctorId, DateOnly from, DateOnly to);

    Task<List<AccountChargeModel>> GetChargesOfDayAsync(int doctorId, DateOnly day);
    Task<List<AccountPaymentModel>> GetPaymentsOfDayAsync(int doctorId, DateOnly day);
    Task<AccountDebtModel> GetDebtAsync(int doctorId);

    /// <summary>Patients who have something to pay or paid something, the largest debt first.</summary>
    Task<(List<PatientBalanceModel> Items, int Total)> GetBalancesAsync(
        int doctorId, AccountFilterParams filter, int pageNumber, int pageSize);

    /// <summary>Everything one patient has to pay for with its payments, the newest first.</summary>
    Task<List<AccountChargeModel>> GetChargesOfPatientAsync(int patientId);

    Task<PatientCharge?> GetWithPaymentsAsync(int chargeId);

    /// <summary>The names used before, the most used first.</summary>
    Task<List<string>> GetTitlesAsync(int doctorId, int take);
}
