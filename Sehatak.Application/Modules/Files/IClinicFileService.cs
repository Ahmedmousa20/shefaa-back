namespace Sehatak.Application.Modules.Files;

/// <summary>
/// The private pictures and PDFs of a clinic. Each clinic has its own folder of each kind, named after the
/// doctor's id from the token. A file is uploaded first, then its name is sent with what it belongs to.
/// </summary>
public interface IClinicFileService
{
    /// <summary>Returns the name of the stored file.</summary>
    Task<string> SaveAsync(string folder, int doctorId, Stream content);

    /// <summary>Null when this clinic has no file with that name.</summary>
    StoredFile? Open(string folder, int doctorId, string? fileName);

    bool Exists(string folder, int doctorId, string? fileName);
    void Delete(string folder, int doctorId, string? fileName);
}

public static class ClinicFolders
{
    public const string Transfers = "transfers";
    /// <summary>The photos of the clinic's own prescriptions, for the doctor only.</summary>
    public const string Medical = "medical";
    public const string Documents = "documents";
}
