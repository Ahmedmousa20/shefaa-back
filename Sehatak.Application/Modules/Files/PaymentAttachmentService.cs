using Sehatak.Core.Enums;
using Sehatak.Core.Exceptions;

namespace Sehatak.Application.Modules.Files;

public class PaymentAttachmentService(IClinicFileService files) : IPaymentAttachmentService
{
    public Task<string> SaveAsync(int doctorId, Stream content) => files.SaveAsync(ClinicFolders.Transfers, doctorId, content);

    public string? GetForPayment(int doctorId, PaymentMethod method, string? fileName)
    {
        if (string.IsNullOrEmpty(fileName) || method != PaymentMethod.Electronic) return null;

        return files.Exists(ClinicFolders.Transfers, doctorId, fileName)
            ? fileName
            : throw new BusinessValidationException("Attach the file again.", "FILE.NOT_FOUND");
    }

    public StoredFile? Open(int doctorId, string? fileName) => files.Open(ClinicFolders.Transfers, doctorId, fileName);

    public void Delete(int doctorId, string? fileName) => files.Delete(ClinicFolders.Transfers, doctorId, fileName);
}
