using Sehatak.Core.Exceptions;

namespace Sehatak.Application.Modules.Files;

public class FileStorageService(IFileStore store) : IFileStorageService
{
    // The address of a public file starts with this. It isn't the name of a folder.
    private const string PublicUrl = "/uploads/";

    public async Task<string> SaveImageAsync(Stream content, string folder, ImageRules rules)
    {
        if (content.Length == 0)
            throw new BusinessValidationException("A file is required.", "FILE.REQUIRED");
        if (content.Length > rules.MaxBytes)
            throw new BusinessValidationException(
                $"The file must be {rules.MaxBytes / 1024 / 1024} MB or smaller.", "FILE.TOO_LARGE");

        var header = new byte[12];
        var read = await content.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false);
        var extension = DetectExtension(header.AsSpan(0, read));
        if (extension == null || (extension == ".webp" && !rules.AllowWebP) || (extension == ".pdf" && !rules.AllowPdf))
            throw new BusinessValidationException("The file isn't an allowed type.",
                rules.AllowPdf ? "FILE.INVALID_IMAGE_OR_PDF" : "FILE.INVALID_TYPE");

        var name = $"{folder}/{Guid.NewGuid():N}{extension}";
        content.Position = 0;
        await store.SaveAsync((rules.IsPrivate ? FileKeys.Private : FileKeys.Public) + name, content, FileKeys.GetContentType(name));

        return (rules.IsPrivate ? FileKeys.Private : PublicUrl) + name;
    }

    public Task<StoredFile?> OpenPrivateAsync(string path) => IsPrivate(path) ? OpenAsync(path) : Task.FromResult<StoredFile?>(null);

    public Task<StoredFile?> OpenPublicAsync(string path) => OpenAsync(FileKeys.Public + path);

    public async Task<bool> PrivateExistsAsync(string path) => IsPrivate(path) && await store.ExistsAsync(path);

    public async Task DeletePrivateAsync(string path)
    {
        if (IsPrivate(path)) await store.DeleteAsync(path);
    }

    private async Task<StoredFile?> OpenAsync(string key)
    {
        var content = FileKeys.IsSafe(key) ? await store.OpenAsync(key) : null;
        return content == null ? null : new StoredFile(content, FileKeys.GetContentType(key));
    }

    private static bool IsPrivate(string path) =>
        path.StartsWith(FileKeys.Private, StringComparison.Ordinal) && FileKeys.IsSafe(path);

    private static string? DetectExtension(ReadOnlySpan<byte> header)
    {
        if (header.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF])) return ".jpg";
        if (header.StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A])) return ".png";
        if (header.Length >= 12 && header.StartsWith("RIFF"u8) && header[8..].StartsWith("WEBP"u8)) return ".webp";
        if (header.StartsWith("%PDF-"u8)) return ".pdf";
        return null;
    }
}
