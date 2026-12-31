using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Sehatak.Core.Common;
using Sehatak.Core.Entities;
using Sehatak.Core.Enums;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Infrastructure.Persistence;

namespace Sehatak.Infrastructure.Repository;

public class AccountRepository(ApplicationDbContext context) : GenericRepository<PatientCharge>(context), IAccountRepository
{
    private const int Paid = (int)PaymentStatus.Paid;

    // A patient owes the fee once they arrive. A fee paid before that counts too, because the money is in.
    // The patient of such an appointment is always known.
    private static readonly Expression<Func<Appointment, bool>> HasFee = a => a.FeeAmount > 0
        && (a.PaymentStatus == Paid
            || a.Status == (int)AppointmentStatus.CheckedIn
            || a.Status == (int)AppointmentStatus.WithDoctor
            || a.Status == (int)AppointmentStatus.Completed);

    public async Task<List<AccountDayModel>> GetDaysAsync(int doctorId, DateOnly from, DateOnly to)
    {
        var fees = await Fees(doctorId)
            .Where(a => a.AppointmentDate >= from && a.AppointmentDate <= to)
            .GroupBy(a => a.AppointmentDate)
            .Select(g => new { Date = g.Key, Amount = g.Sum(a => a.FeeAmount!.Value) })
            .ToListAsync();
        var charges = await Charges(doctorId)
            .Where(c => c.ChargeDate >= from && c.ChargeDate <= to)
            .GroupBy(c => c.ChargeDate)
            .Select(g => new { Date = g.Key, Amount = g.Sum(c => c.Amount) })
            .ToListAsync();
        var feePayments = await Fees(doctorId)
            .Where(a => a.PaymentStatus == Paid && a.FeePaidOn >= from && a.FeePaidOn <= to)
            .GroupBy(a => new { Date = a.FeePaidOn!.Value, a.PaymentMethod })
            .Select(g => new { g.Key.Date, g.Key.PaymentMethod, Amount = g.Sum(a => a.FeeAmount!.Value) })
            .ToListAsync();
        var chargePayments = await Payments(doctorId)
            .Where(p => p.PaymentDate >= from && p.PaymentDate <= to)
            .GroupBy(p => new { Date = p.PaymentDate, p.PaymentMethod })
            .Select(g => new { g.Key.Date, g.Key.PaymentMethod, Amount = g.Sum(p => p.Amount) })
            .ToListAsync();

        var days = new SortedDictionary<DateOnly, AccountDayModel>();
        AccountDayModel Day(DateOnly date)
        {
            if (!days.TryGetValue(date, out var day)) days[date] = day = new AccountDayModel { Date = date };
            return day;
        }

        foreach (var fee in fees) Day(fee.Date).VisitFees = fee.Amount;
        foreach (var charge in charges) Day(charge.Date).OtherCharges = charge.Amount;
        foreach (var payment in feePayments.Concat(chargePayments))
        {
            if (payment.PaymentMethod == (int)PaymentMethod.Cash) Day(payment.Date).ReceivedCash += payment.Amount;
            else Day(payment.Date).ReceivedElectronic += payment.Amount;
        }

        return days.Values.ToList();
    }

    public Task<List<AccountChargeModel>> GetChargesOfDayAsync(int doctorId, DateOnly day) =>
        LoadChargesAsync(
            Fees(doctorId).Where(a => a.AppointmentDate == day),
            Charges(doctorId).Where(c => c.ChargeDate == day));

    public Task<List<AccountChargeModel>> GetChargesOfPatientAsync(int patientId) =>
        LoadChargesAsync(
            context.Set<Appointment>().AsNoTracking().Where(HasFee).Where(a => a.FkPatientId == patientId),
            context.Set<PatientCharge>().AsNoTracking().Where(c => c.FkPatientId == patientId));

    public async Task<List<AccountPaymentModel>> GetPaymentsOfDayAsync(int doctorId, DateOnly day)
    {
        var fees = await Fees(doctorId)
            .Where(a => a.PaymentStatus == Paid && a.FeePaidOn == day)
            .OrderBy(a => a.Id)
            .Select(a => new AccountPaymentModel
            {
                AppointmentId = a.Id,
                PatientId = a.FkPatientId!.Value,
                PatientName = a.Patient!.Name,
                VisitType = (VisitType)a.VisitType,
                Date = day,
                Amount = a.FeeAmount!.Value,
                PaymentMethod = (PaymentMethod)a.PaymentMethod,
                HasAttachment = a.PaymentAttachment != null
            })
            .ToListAsync();
        var payments = await Payments(doctorId)
            .Where(p => p.PaymentDate == day)
            .OrderBy(p => p.Id)
            .Select(p => new AccountPaymentModel
            {
                PaymentId = p.Id,
                PatientId = p.Charge!.FkPatientId,
                PatientName = p.Charge.Patient!.Name,
                Title = p.Charge.Title,
                Date = day,
                Amount = p.Amount,
                PaymentMethod = (PaymentMethod)p.PaymentMethod,
                HasAttachment = p.Attachment != null,
                Notes = p.Notes
            })
            .ToListAsync();

        return [.. fees, .. payments];
    }

    public async Task<AccountDebtModel> GetDebtAsync(int doctorId) =>
        await Balances(doctorId, context.Set<Patient>().Where(p => p.FkDoctorId == doctorId))
            .Where(b => b.Charged > b.Paid)
            .GroupBy(b => 1)
            .Select(g => new AccountDebtModel { Remaining = g.Sum(b => b.Charged - b.Paid), PatientsCount = g.Count() })
            .FirstOrDefaultAsync() ?? new AccountDebtModel();

    public async Task<(List<PatientBalanceModel> Items, int Total)> GetBalancesAsync(
        int doctorId, AccountFilterParams filter, int pageNumber, int pageSize)
    {
        var patients = context.Set<Patient>().Where(p => p.FkDoctorId == doctorId);

        var search = MobileNumber.ToLatinDigits(filter.Search ?? string.Empty).Trim().ToLowerInvariant();
        if (search.Length > 0)
            patients = patients.Where(p => p.Name.ToLower().Contains(search)
                || p.Mobile.Contains(search)
                || (p.PatientCode != null && p.PatientCode.ToLower().Contains(search)));

        var balances = Balances(doctorId, patients);
        balances = filter.OnlyOwing ? balances.Where(b => b.Charged > b.Paid) : balances.Where(b => b.Charged > 0);

        var total = await balances.CountAsync();
        var items = await balances
            .OrderByDescending(b => b.Charged - b.Paid).ThenByDescending(b => b.PatientId)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, total);
    }

    public Task<PatientCharge?> GetWithPaymentsAsync(int chargeId) =>
        GetAll().Include(c => c.Payments).FirstOrDefaultAsync(c => c.Id == chargeId);

    public Task<List<string>> GetTitlesAsync(int doctorId, int take) =>
        Charges(doctorId)
            .GroupBy(c => c.Title)
            .OrderByDescending(g => g.Count()).ThenBy(g => g.Key)
            .Select(g => g.Key)
            .Take(take)
            .ToListAsync();

    private IQueryable<Appointment> Fees(int doctorId) =>
        context.Set<Appointment>().AsNoTracking().Where(a => a.FkDoctorId == doctorId).Where(HasFee);

    private IQueryable<PatientCharge> Charges(int doctorId) =>
        context.Set<PatientCharge>().AsNoTracking().Where(c => c.FkDoctorId == doctorId);

    private IQueryable<ChargePayment> Payments(int doctorId) =>
        context.Set<ChargePayment>().AsNoTracking().Where(p => p.Charge!.FkDoctorId == doctorId);

    // Adds up all the money once for each patient. Asking about each patient alone took over a second in a clinic with 20,000.
    private IQueryable<PatientBalanceModel> Balances(int doctorId, IQueryable<Patient> patients)
    {
        var totals = Fees(doctorId)
            .Select(a => new { PatientId = a.FkPatientId!.Value, Charged = a.FeeAmount!.Value, Paid = a.PaymentStatus == Paid ? a.FeeAmount!.Value : 0 })
            .Concat(Charges(doctorId).Select(c => new { PatientId = c.FkPatientId, Charged = c.Amount, Paid = c.Payments.Sum(p => p.Amount) }))
            .GroupBy(x => x.PatientId)
            .Select(g => new { PatientId = g.Key, Charged = g.Sum(x => x.Charged), Paid = g.Sum(x => x.Paid) });

        return patients.Join(totals, p => p.Id, t => t.PatientId, (p, t) => new PatientBalanceModel
        {
            PatientId = p.Id,
            PatientName = p.Name,
            PatientMobile = p.Mobile,
            Charged = t.Charged,
            Paid = t.Paid
        });
    }

    private static async Task<List<AccountChargeModel>> LoadChargesAsync(
        IQueryable<Appointment> feesQuery, IQueryable<PatientCharge> chargesQuery)
    {
        var fees = await feesQuery
            .Select(a => new
            {
                a.Id, PatientId = a.FkPatientId!.Value, a.Patient!.Name, a.VisitType, a.AppointmentDate, a.PaymentStatus, a.FeePaidOn, a.PaymentMethod,
                HasAttachment = a.PaymentAttachment != null,
                Fee = a.FeeAmount!.Value
            })
            .ToListAsync();
        var charges = await chargesQuery.Include(c => c.Patient).Include(c => c.Payments).ToListAsync();

        var feeModels = fees.Select(a => new AccountChargeModel
        {
            AppointmentId = a.Id,
            PatientId = a.PatientId,
            PatientName = a.Name,
            VisitType = (VisitType)a.VisitType,
            Date = a.AppointmentDate,
            Amount = a.Fee,
            Paid = a.PaymentStatus == Paid ? a.Fee : 0,
            PaymentMethod = (PaymentMethod)a.PaymentMethod,
            // Paid in one go, on its appointment
            Payments = a.PaymentStatus != Paid ? [] :
            [
                new AccountPaymentModel
                {
                    AppointmentId = a.Id,
                    PatientId = a.PatientId,
                    PatientName = a.Name,
                    VisitType = (VisitType)a.VisitType,
                    Date = a.FeePaidOn ?? a.AppointmentDate,
                    Amount = a.Fee,
                    PaymentMethod = (PaymentMethod)a.PaymentMethod,
                    HasAttachment = a.HasAttachment
                }
            ]
        });
        var chargeModels = charges.Select(c => new AccountChargeModel
        {
            ChargeId = c.Id,
            PatientId = c.FkPatientId,
            PatientName = c.Patient!.Name,
            Title = c.Title,
            Date = c.ChargeDate,
            Amount = c.Amount,
            Paid = c.Payments.Sum(p => p.Amount),
            Notes = c.Notes,
            Payments = c.Payments.OrderBy(p => p.PaymentDate).ThenBy(p => p.Id).Select(p => new AccountPaymentModel
            {
                PaymentId = p.Id,
                PatientId = c.FkPatientId,
                PatientName = c.Patient.Name,
                Title = c.Title,
                Date = p.PaymentDate,
                Amount = p.Amount,
                PaymentMethod = (PaymentMethod)p.PaymentMethod,
                HasAttachment = p.Attachment != null,
                Notes = p.Notes
            }).ToList()
        });

        return feeModels.Concat(chargeModels)
            .OrderByDescending(c => c.Date).ThenByDescending(c => c.ChargeId ?? 0).ThenByDescending(c => c.AppointmentId ?? 0)
            .ToList();
    }
}
