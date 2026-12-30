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
    Task<StoredFile?> OpenAsync(string folder, int doctorId, string? fileName);

    /// <summary>Asks the user to attach the file again when this clinic has no file with one of the names.</summary>
    Task EnsureExistAsync(string folder, int doctorId, IEnumerable<string> fileNames);

    Task DeleteAsync(string folder, int doctorId, string? fileName);
}

public static class ClinicFolders
{
    public const string Transfers = "transfers";
    /// <summary>The photos of the clinic's own prescriptions, for the doctor only.</summary>
    public const string Medical = "medical";
    public const string Documents = "documents";
}
