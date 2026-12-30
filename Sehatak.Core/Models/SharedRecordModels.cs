using System.Text.Json.Serialization;
using Sehatak.Core.Enums;

namespace Sehatak.Core.Models;

/// <summary>A patient of another doctor with the same mobile. Nothing medical, because they may be someone else.</summary>
public class SharedPersonModel
{
    public int PatientId { get; set; }
    public string Name { get; set; } = string.Empty;
    public Gender? Gender { get; set; }
    public DateOnly? BirthDate { get; set; }
    /// <summary>The doctor said that this is the same person.</summary>
    public bool IsConfirmed { get; set; }
}

public class SpecialtyNameModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
}

/// <summary>Something from another doctor.</summary>
public abstract class SharedEntryModel
{
    /// <summary>Never leaves the API.</summary>
    [JsonIgnore]
    public int FkDoctorId { get; set; }
    /// <summary>Tells the other doctors of one record apart without saying who they are: 1, 2 and so on.</summary>
    public int DoctorNumber { get; set; }
}

/// <summary>
/// What a patient has with other doctors. Nothing in it says who they are,
/// except DoctorNames, which only the printed file asks for.
/// </summary>
public class SharedRecordModel
{
    /// <summary>The specialty of the doctor who is looking.</summary>
    public SpecialtyNameModel OwnSpecialty { get; set; } = new();
    /// <summary>In the order of DoctorNumber. Only for the printed file.</summary>
    public List<string>? DoctorNames { get; set; }
    public List<SharedVisitModel> Visits { get; set; } = [];
    public List<SharedDocumentModel> Documents { get; set; } = [];
}

public class SharedVisitModel : SharedEntryModel
{
    public int FkAppointmentId { get; set; }
    public SpecialtyNameModel Specialty { get; set; } = new();
    public DateTime VisitDate { get; set; }
    public VisitType VisitType { get; set; }
    public string? Notes { get; set; }
    public SharedPrescriptionModel? Prescription { get; set; }
    public List<VisitRequestModel> Requests { get; set; } = [];
}

public class SharedPrescriptionModel
{
    public string? Content { get; set; }
    public List<SharedPrescriptionItemModel> Items { get; set; } = [];
    public List<string> Photos { get; set; } = [];
}

public class SharedPrescriptionItemModel
{
    public string DrugName { get; set; } = string.Empty;
    public string? Instructions { get; set; }
    public string? Notes { get; set; }
}

public class SharedDocumentModel : SharedEntryModel
{
    public int Id { get; set; }
    public int? FkAppointmentId { get; set; }
    public SpecialtyNameModel Specialty { get; set; } = new();
    public MedicalDocumentType DocumentType { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateOnly DocumentDate { get; set; }
    public string? Notes { get; set; }
    public List<string> Files { get; set; } = [];
}
