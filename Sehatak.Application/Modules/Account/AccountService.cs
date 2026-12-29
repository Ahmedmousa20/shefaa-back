using Sehatak.Application.Modules.Files;
using Sehatak.Core.Common;
using Sehatak.Core.Entities;
using Sehatak.Core.Enums;
using Sehatak.Core.Exceptions;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Core.Models.SharedModels.Response;
using Sehatak.Infrastructure.Repository;
using Sehatak.Infrastructure.UnitOfWork;

namespace Sehatak.Application.Modules.Account;

public class AccountService(
    IAccountRepository accountRepository,
    IGenericRepository<ChargePayment> paymentRepository,
    IGenericRepository<Core.Entities.Patient> patientRepository,
    IPaymentAttachmentService attachmentService,
    IUnitOfWork unitOfWork) : IAccountService
{
    private const int MaxTitleLength = 200;
    private const int MaxNotesLength = 500;
    private const decimal MaxAmount = 10_000_000;
    private const int TitlesCount = 50;

    public async Task<AccountDayDetailsModel> GetDayAsync(int doctorId, DateOnly day)
    {
        var totals = await accountRepository.GetDaysAsync(doctorId, day, day);

        return new AccountDayDetailsModel
        {
            Totals = totals.FirstOrDefault() ?? new AccountDayModel { Date = day },
            Charges = await accountRepository.GetChargesOfDayAsync(doctorId, day),
            Payments = await accountRepository.GetPaymentsOfDayAsync(doctorId, day)
        };
    }

    public Task<List<AccountDayModel>> GetMonthAsync(int doctorId, int year, int month)
    {
        if (year is < 2000 or > 2100 || month is < 1 or > 12)
            throw new BusinessValidationException("Choose a valid month.", "COMMON.INVALID_DATE");

        var firstDay = new DateOnly(year, month, 1);
        return accountRepository.GetDaysAsync(doctorId, firstDay, firstDay.AddMonths(1).AddDays(-1));
    }

    public Task<AccountDebtModel> GetDebtAsync(int doctorId) => accountRepository.GetDebtAsync(doctorId);

    public async Task<PaginatedResult<PatientBalanceModel>> GetBalancesAsync(
        int doctorId, PagingAndSortingParams paging, AccountFilterParams filter)
    {
        var (items, total) = await accountRepository.GetBalancesAsync(doctorId, filter, paging.PageNumber, paging.PageSize);

        return new PaginatedResult<PatientBalanceModel>
        {
            List = items,
            PaginationInfo = new PagingInfo
            {
                CurrentPage = paging.PageNumber,
                PageSize = paging.PageSize,
                TotalPages = (int)Math.Ceiling(total / (double)paging.PageSize),
                TotalItems = total
            }
        };
    }

    public async Task<PatientAccountModel> GetPatientAccountAsync(int doctorId, int patientId)
    {
        var patient = await GetPatientAsync(doctorId, patientId);
        var charges = await accountRepository.GetChargesOfPatientAsync(patientId);

        return new PatientAccountModel
        {
            PatientId = patient.Id,
            PatientName = patient.Name,
            PatientMobile = patient.Mobile,
            Charged = charges.Sum(c => c.Amount),
            Paid = charges.Sum(c => c.Paid),
            Charges = charges
        };
    }

    public Task<List<string>> GetTitlesAsync(int doctorId) => accountRepository.GetTitlesAsync(doctorId, TitlesCount);

    public async Task AddChargeAsync(int doctorId, SaveChargeModel model)
    {
        ValidateCharge(model);
        var patient = await GetPatientAsync(doctorId, model.PatientId);

        var charge = new PatientCharge { FkDoctorId = doctorId, FkPatientId = patient.Id };
        ApplyCharge(charge, model);

        if (model.PaidNow != 0)
        {
            var payment = new SavePaymentModel
            {
                Amount = model.PaidNow, Date = model.Date, PaymentMethod = model.PaymentMethod, Attachment = model.Attachment
            };
            charge.Payments.Add(await NewPaymentAsync(charge, payment));
        }

        await accountRepository.AddAsync(charge);
        await accountRepository.SaveChangesAsync();
    }

    public Task UpdateChargeAsync(int doctorId, int chargeId, SaveChargeModel model)
    {
        ValidateCharge(model);

        return ChangeChargeAsync(doctorId, chargeId, charge =>
        {
            if (model.Amount < charge.Payments.Sum(p => p.Amount))
                throw new BusinessValidationException("The patient already paid more than this amount.", "ACCOUNTS.LESS_THAN_PAID");
            ApplyCharge(charge, model);
            return Task.CompletedTask;
        });
    }

    public Task DeleteChargeAsync(int doctorId, int chargeId) =>
        ChangeChargeAsync(doctorId, chargeId, charge =>
        {
            if (charge.Payments.Count > 0)
                throw new BusinessValidationException("Delete the payments of this charge first.", "ACCOUNTS.HAS_PAYMENTS");
            accountRepository.Remove(charge);
            return Task.CompletedTask;
        });

    public Task AddPaymentAsync(int doctorId, int chargeId, SavePaymentModel model) =>
        ChangeChargeAsync(doctorId, chargeId, async charge => charge.Payments.Add(await NewPaymentAsync(charge, model)));

    public async Task DeletePaymentAsync(int doctorId, int paymentId)
    {
        var payment = await GetPaymentAsync(doctorId, paymentId);

        paymentRepository.Remove(payment);
        await paymentRepository.SaveChangesAsync();
        await attachmentService.DeleteAsync(doctorId, payment.Attachment);
    }

    public async Task<StoredFile?> OpenAttachmentAsync(int doctorId, int paymentId) =>
        await attachmentService.OpenAsync(doctorId, (await GetPaymentAsync(doctorId, paymentId)).Attachment);

    /// <summary>The lock keeps two payments at the same moment from passing what is left.</summary>
    private Task<int> ChangeChargeAsync(int doctorId, int chargeId, Func<PatientCharge, Task> change) =>
        unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var charge = await accountRepository.GetWithPaymentsAsync(chargeId);
            if (charge == null || charge.FkDoctorId != doctorId) throw new NotFoundException("Charge", chargeId);

            await change(charge);
            return await accountRepository.SaveChangesAsync();
        }, $"charge:{chargeId}");

    private async Task<ChargePayment> NewPaymentAsync(PatientCharge charge, SavePaymentModel model)
    {
        EnsureAmount(model.Amount);
        EnsureDate(model.Date);
        EnsureNotes(model.Notes);
        if (!Enum.IsDefined(model.PaymentMethod))
            throw new BusinessValidationException("Unknown payment method.");
        if (model.Amount > charge.Amount - charge.Payments.Sum(p => p.Amount))
            throw new BusinessValidationException("The payment is more than what is left.", "ACCOUNTS.MORE_THAN_REMAINING");

        return new ChargePayment
        {
            Amount = model.Amount,
            PaymentDate = model.Date,
            PaymentMethod = (int)model.PaymentMethod,
            Attachment = await attachmentService.GetForPaymentAsync(charge.FkDoctorId, model.PaymentMethod, model.Attachment),
            Notes = Clean(model.Notes)
        };
    }

    private static void ApplyCharge(PatientCharge charge, SaveChargeModel model)
    {
        charge.Title = model.Title.Trim();
        charge.Amount = model.Amount;
        charge.ChargeDate = model.Date;
        charge.Notes = Clean(model.Notes);
    }

    private static void ValidateCharge(SaveChargeModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Title) || model.Title.Trim().Length > MaxTitleLength)
            throw new BusinessValidationException("Write what the charge is for.", "ACCOUNTS.TITLE_REQUIRED");
        EnsureAmount(model.Amount);
        EnsureDate(model.Date);
        EnsureNotes(model.Notes);
    }

    private static void EnsureAmount(decimal amount)
    {
        if (amount <= 0 || amount > MaxAmount || decimal.Round(amount, 2) != amount)
            throw new BusinessValidationException("Enter a valid amount.", "ACCOUNTS.INVALID_AMOUNT");
    }

    private static void EnsureDate(DateOnly date)
    {
        if (date > ClinicClock.Today || date.Year < 2000)
            throw new BusinessValidationException("The date can't be in the future.", "ACCOUNTS.INVALID_DATE");
    }

    private static void EnsureNotes(string? notes)
    {
        if (notes?.Length > MaxNotesLength)
            throw new BusinessValidationException($"Notes can't be longer than {MaxNotesLength} characters.", "ACCOUNTS.NOTES_TOO_LONG");
    }

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    private async Task<ChargePayment> GetPaymentAsync(int doctorId, int paymentId) =>
        await paymentRepository.FirstOrDefaultAsync(p => p.Id == paymentId && p.Charge!.FkDoctorId == doctorId)
            ?? throw new NotFoundException("Payment", paymentId);

    private async Task<Core.Entities.Patient> GetPatientAsync(int doctorId, int patientId) =>
        await patientRepository.FirstOrDefaultAsync(p => p.Id == patientId && p.FkDoctorId == doctorId)
            ?? throw new NotFoundException("Patient", patientId);
}
