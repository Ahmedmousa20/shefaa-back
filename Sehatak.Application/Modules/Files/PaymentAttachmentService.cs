using Sehatak.Core.Enums;

namespace Sehatak.Application.Modules.Files;

public class PaymentAttachmentService(IClinicFileService files) : IPaymentAttachmentService
{
    public Task<string> SaveAsync(int doctorId, Stream content) => files.SaveAsync(ClinicFolders.Transfers, doctorId, content);

    public async Task<string?> GetForPaymentAsync(int doctorId, PaymentMethod method, string? fileName)
    {
        if (string.IsNullOrEmpty(fileName) || method != PaymentMethod.Electronic) return null;

        await files.EnsureExistAsync(ClinicFolders.Transfers, doctorId, [fileName]);
        return fileName;
    }

    public Task<StoredFile?> OpenAsync(int doctorId, string? fileName) => files.OpenAsync(ClinicFolders.Transfers, doctorId, fileName);

    public Task DeleteAsync(int doctorId, string? fileName) => files.DeleteAsync(ClinicFolders.Transfers, doctorId, fileName);
}
