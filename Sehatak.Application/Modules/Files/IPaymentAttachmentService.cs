using Sehatak.Core.Enums;

namespace Sehatak.Application.Modules.Files;

/// <summary>
/// The picture or PDF of an electronic transfer that a patient made to the clinic. The file is uploaded first,
/// then its name is sent with the payment. Each clinic has its own private folder.
/// </summary>
public interface IPaymentAttachmentService
{
    /// <summary>Returns the name to send with the payment.</summary>
    Task<string> SaveAsync(int doctorId, Stream content);

    /// <summary>
    /// The name to store with a payment. Null when nothing was attached or the payment is in cash.
    /// Refuses a name that isn't in this clinic's folder.
    /// </summary>
    Task<string?> GetForPaymentAsync(int doctorId, PaymentMethod method, string? fileName);

    Task<StoredFile?> OpenAsync(int doctorId, string? fileName);
    Task DeleteAsync(int doctorId, string? fileName);
}
