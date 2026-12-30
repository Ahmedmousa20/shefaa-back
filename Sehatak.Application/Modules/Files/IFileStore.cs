namespace Sehatak.Application.Modules.Files;

/// <summary>
/// Where the bytes of the uploaded files are kept: a folder of this server, or cloud storage.
/// A key looks like "private/receipts/5/name.png" or "public/doctors/5/name.png".
/// </summary>
public interface IFileStore
{
    Task SaveAsync(string key, Stream content, string contentType);

    /// <summary>Null when there is no such file.</summary>
    Task<Stream?> OpenAsync(string key);

    Task<bool> ExistsAsync(string key);
    Task DeleteAsync(string key);
}
