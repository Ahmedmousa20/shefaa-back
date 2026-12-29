using Sehatak.Core.Enums;
using Sehatak.Core.Exceptions;

namespace Sehatak.Application.Modules.Files;

public class PaymentAttachmentService(IFileStorageService fileStorage) : IPaymentAttachmentService
{
    private static readonly ImageRules Rules = new(10 * 1024 * 1024, AllowWebP: false, IsPrivate: true, AllowPdf: true);

    public async Task<string> SaveAsync(int doctorId, Stream content) =>
        Path.GetFileName(await fileStorage.SaveImageAsync(content, $"transfers/{doctorId}", Rules));

    public string? GetForPayment(int doctorId, PaymentMethod method, string? fileName)
    {
        if (string.IsNullOrEmpty(fileName) || method != PaymentMethod.Electronic) return null;

        using var content = Open(doctorId, fileName)?.Content;
        return content != null ? fileName : throw new BusinessValidationException("Attach the file again.", "FILE.NOT_FOUND");
    }

    public StoredFile? Open(int doctorId, string? fileName) =>
        IsPlainName(fileName) ? fileStorage.OpenPrivate(GetPath(doctorId, fileName!)) : null;

    public void Delete(int doctorId, string? fileName)
    {
        if (IsPlainName(fileName)) fileStorage.DeletePrivate(GetPath(doctorId, fileName!));
    }

    // The name comes from the browser, so it must not lead to another clinic's folder
    private static bool IsPlainName(string? fileName) =>
        !string.IsNullOrEmpty(fileName) && !fileName.Contains('/') && !fileName.Contains('\\');

    private static string GetPath(int doctorId, string fileName) => $"private/transfers/{doctorId}/{fileName}";
}
