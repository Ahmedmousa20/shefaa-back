namespace Sehatak.Core.Exceptions;

/// <summary>Only one patient can be with the doctor at a time.</summary>
public class PatientInExamException : ConflictException
{
    /// <summary>The patient who is with the doctor now.</summary>
    public string PatientName { get; }

    public PatientInExamException(string patientName)
        : base("Another patient is with the doctor. Finish that visit first.", "BOOKING.PATIENT_IN_EXAM")
    {
        PatientName = patientName;
    }
}
