using Sehatak.Core.Exceptions;

namespace Sehatak.Application.Modules.Files;

public class ClinicFileService(IFileStorageService fileStorage) : IClinicFileService
{
    private static readonly ImageRules Rules = new(10 * 1024 * 1024, AllowWebP: false, IsPrivate: true, AllowPdf: true);

    public async Task<string> SaveAsync(string folder, int doctorId, Stream content) =>
        Path.GetFileName(await fileStorage.SaveImageAsync(content, $"{folder}/{doctorId}", Rules));

    public async Task<StoredFile?> OpenAsync(string folder, int doctorId, string? fileName) =>
        IsPlainName(fileName) ? await fileStorage.OpenPrivateAsync(GetPath(folder, doctorId, fileName!)) : null;

    public async Task EnsureExistAsync(string folder, int doctorId, IEnumerable<string> fileNames)
    {
        foreach (var name in fileNames)
        {
            if (!IsPlainName(name) || !await fileStorage.PrivateExistsAsync(GetPath(folder, doctorId, name)))
                throw new BusinessValidationException("Attach the file again.", "FILE.NOT_FOUND");
        }
    }

    public async Task DeleteAsync(string folder, int doctorId, string? fileName)
    {
        if (IsPlainName(fileName)) await fileStorage.DeletePrivateAsync(GetPath(folder, doctorId, fileName!));
    }

    // The name comes from the browser, so it must not lead to another clinic's folder
    private static bool IsPlainName(string? fileName) =>
        !string.IsNullOrEmpty(fileName) && !fileName.Contains('/') && !fileName.Contains('\\');

    private static string GetPath(string folder, int doctorId, string fileName) => $"private/{folder}/{doctorId}/{fileName}";
}
