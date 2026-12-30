using Sehatak.Core.Enums;

namespace Sehatak.Core.Models;

/// <summary>What a patient has to pay for: a visit fee (AppointmentId) or other work (ChargeId and Title).</summary>
public class AccountChargeModel
{
    public int? ChargeId { get; set; }
    public int? AppointmentId { get; set; }
    public int PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public string? Title { get; set; }
    /// <summary>Only for a visit fee.</summary>
    public VisitType? VisitType { get; set; }
    public DateOnly Date { get; set; }
    public decimal Amount { get; set; }
    /// <summary>Everything paid towards it so far, whatever the day.</summary>
    public decimal Paid { get; set; }
    public decimal Remaining => Amount - Paid;
    /// <summary>Only for a visit fee: the method chosen when booking.</summary>
    public PaymentMethod? PaymentMethod { get; set; }
    public string? Notes { get; set; }
    public List<AccountPaymentModel> Payments { get; set; } = [];
}

/// <summary>Money received from a patient, on the day it was received.</summary>
public class AccountPaymentModel
{
    /// <summary>Null for a visit fee, which is collected on its appointment.</summary>
    public int? PaymentId { get; set; }
    /// <summary>Only for a visit fee.</summary>
    public int? AppointmentId { get; set; }
    public int PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    /// <summary>The work it was paid for. Null for a visit fee.</summary>
    public string? Title { get; set; }
    /// <summary>Only for a visit fee.</summary>
    public VisitType? VisitType { get; set; }
    public DateOnly Date { get; set; }
    public decimal Amount { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public bool HasAttachment { get; set; }
    public string? Notes { get; set; }
}

/// <summary>The money of one day: the work done on it, and what was received on it for any work.</summary>
public class AccountDayModel
{
    public DateOnly Date { get; set; }
    public decimal VisitFees { get; set; }
    public decimal OtherCharges { get; set; }
    public decimal ReceivedCash { get; set; }
    public decimal ReceivedElectronic { get; set; }
    public decimal Charged => VisitFees + OtherCharges;
    public decimal Received => ReceivedCash + ReceivedElectronic;
}

public class AccountDayDetailsModel
{
    public AccountDayModel Totals { get; set; } = new();
    public List<AccountChargeModel> Charges { get; set; } = [];
    public List<AccountPaymentModel> Payments { get; set; } = [];
}

/// <summary>What all the patients still owe today.</summary>
public class AccountDebtModel
{
    public decimal Remaining { get; set; }
    public int PatientsCount { get; set; }
}

public class PatientBalanceModel
{
    public int PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public string PatientMobile { get; set; } = string.Empty;
    public decimal Charged { get; set; }
    public decimal Paid { get; set; }
    public decimal Remaining => Charged - Paid;
}

public class PatientAccountModel : PatientBalanceModel
{
    public List<AccountChargeModel> Charges { get; set; } = [];
}

public class SaveChargeModel
{
    /// <summary>Only when adding. A charge doesn't move to another patient.</summary>
    public int PatientId { get; set; }
    public string Title { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public DateOnly Date { get; set; }
    public string? Notes { get; set; }

    /// <summary>Only when adding: what the patient paid at once, on the same day.</summary>
    public decimal PaidNow { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    /// <summary>The name of an uploaded transfer file, for an electronic payment. Optional.</summary>
    public string? Attachment { get; set; }
}

public class SavePaymentModel
{
    public decimal Amount { get; set; }
    public DateOnly Date { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    /// <summary>The name of an uploaded transfer file, for an electronic payment. Optional.</summary>
    public string? Attachment { get; set; }
    public string? Notes { get; set; }
}

/// <summary>How a visit fee was paid. Without a method, the one chosen when booking is kept.</summary>
public class CollectFeeModel
{
    public PaymentMethod? PaymentMethod { get; set; }
    /// <summary>The name of an uploaded transfer file, for an electronic payment. Optional.</summary>
    public string? Attachment { get; set; }
}
