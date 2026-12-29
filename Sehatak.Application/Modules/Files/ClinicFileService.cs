namespace Sehatak.Application.Modules.Files;

public class ClinicFileService(IFileStorageService fileStorage) : IClinicFileService
{
    private static readonly ImageRules Rules = new(10 * 1024 * 1024, AllowWebP: false, IsPrivate: true, AllowPdf: true);

    public async Task<string> SaveAsync(string folder, int doctorId, Stream content) =>
        Path.GetFileName(await fileStorage.SaveImageAsync(content, $"{folder}/{doctorId}", Rules));

    public StoredFile? Open(string folder, int doctorId, string? fileName) =>
        IsPlainName(fileName) ? fileStorage.OpenPrivate(GetPath(folder, doctorId, fileName!)) : null;

    public bool Exists(string folder, int doctorId, string? fileName)
    {
        using var content = Open(folder, doctorId, fileName)?.Content;
        return content != null;
    }

    public void Delete(string folder, int doctorId, string? fileName)
    {
        if (IsPlainName(fileName)) fileStorage.DeletePrivate(GetPath(folder, doctorId, fileName!));
    }

    // The name comes from the browser, so it must not lead to another clinic's folder
    private static bool IsPlainName(string? fileName) =>
        !string.IsNullOrEmpty(fileName) && !fileName.Contains('/') && !fileName.Contains('\\');

    private static string GetPath(string folder, int doctorId, string fileName) => $"private/{folder}/{doctorId}/{fileName}";
}
