using Sehatak.Core.Exceptions;

namespace Sehatak.Application.Modules.Files;

public class FileStorageService : IFileStorageService
{
    private const string PublicPrefix = "/uploads/";
    private const string PrivatePrefix = "private/";

    private readonly FileStorageOptions _options;

    public FileStorageService(FileStorageOptions options)
    {
        _options = options;
    }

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
        var target = Resolve(rules.IsPrivate ? _options.PrivateRoot : _options.PublicRoot, name);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);

        content.Position = 0;
        await using var file = new FileStream(target, FileMode.CreateNew);
        await content.CopyToAsync(file);

        return (rules.IsPrivate ? PrivatePrefix : PublicPrefix) + name;
    }

    public StoredFile? OpenPrivate(string path)
    {
        var target = ResolvePrivate(path);
        if (!File.Exists(target)) return null;

        var contentType = Path.GetExtension(target) switch
        {
            ".png" => "image/png",
            ".pdf" => "application/pdf",
            _ => "image/jpeg"
        };
        return new StoredFile(File.OpenRead(target), contentType);
    }

    public void DeletePrivate(string path)
    {
        var target = ResolvePrivate(path);
        if (File.Exists(target)) File.Delete(target);
    }

    private string? ResolvePrivate(string path) =>
        path.StartsWith(PrivatePrefix, StringComparison.Ordinal)
            ? Resolve(_options.PrivateRoot, path[PrivatePrefix.Length..])
            : null;

    private static string Resolve(string root, string relativePath)
    {
        var fullRoot = Path.GetFullPath(root) + Path.DirectorySeparatorChar;
        var target = Path.GetFullPath(Path.Combine(fullRoot, relativePath));
        return target.StartsWith(fullRoot, StringComparison.Ordinal)
            ? target
            : throw new BusinessValidationException("Invalid file path.");
    }

    private static string? DetectExtension(ReadOnlySpan<byte> header)
    {
        if (header.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF])) return ".jpg";
        if (header.StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A])) return ".png";
        if (header.Length >= 12 && header.StartsWith("RIFF"u8) && header[8..].StartsWith("WEBP"u8)) return ".webp";
        if (header.StartsWith("%PDF-"u8)) return ".pdf";
        return null;
    }
}
