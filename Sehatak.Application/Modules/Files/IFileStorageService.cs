namespace Sehatak.Application.Modules.Files;

public interface IFileStorageService
{
    /// <summary>
    /// Stores an image, or a PDF where the rules allow it, after checking its size and its real content, and returns its path.
    /// The name and content type sent by the browser are never trusted.
    /// </summary>
    Task<string> SaveImageAsync(Stream content, string folder, ImageRules rules);

    /// <summary>Opens a private file by the path SaveImageAsync returned, or null when it is missing.</summary>
    Task<StoredFile?> OpenPrivateAsync(string path);

    /// <summary>Opens a file that anyone may see, such as a doctor's photo. The path comes after /uploads/.</summary>
    Task<StoredFile?> OpenPublicAsync(string path);

    Task<bool> PrivateExistsAsync(string path);
    Task DeletePrivateAsync(string path);
}

/// <param name="IsPrivate">Private files are never served by URL, only through an authorized endpoint.</param>
public record ImageRules(long MaxBytes, bool AllowWebP, bool IsPrivate, bool AllowPdf = false);

public record StoredFile(Stream Content, string ContentType);
