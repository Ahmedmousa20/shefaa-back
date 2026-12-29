namespace Sehatak.Core.Models.Public;

/// <summary>What the QR code of a patient opens. It never holds a diagnosis, a doctor's notes, a mobile or money.</summary>
public class PublicPatientRecordModel
{
    public string PatientName { get; set; } = string.Empty;

    /// <summary>The doctor who printed the code first, then the other doctors of the same patient.</summary>
    public List<PublicRecordDoctorModel> Doctors { get; set; } = [];
}

public class PublicRecordDoctorModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public SpecialtyNameModel Specialty { get; set; } = new();
    public List<SharedVisitModel> Visits { get; set; } = [];
    public List<SharedDocumentModel> Documents { get; set; } = [];
}
