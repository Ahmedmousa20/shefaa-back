using Sehatak.Core.Models.Public;

namespace Sehatak.Application.Modules.PageConfig;

public interface IPublicPageService
{
    /// <summary>The published page behind a link.</summary>
    Task<PublicDoctorProfileModel> GetAsync(string slug);

    Task<PublicDoctorProfileModel> ToModelAsync(Core.Entities.Doctor doctor);

    Task<List<string>> GetSlotsAsync(string slug, int branchId, DateOnly date, Core.Enums.VisitType visitType);

    /// <summary>A booking a patient makes. The answer carries nothing from the stored patient file.</summary>
    Task<PublicBookingResultModel> BookAsync(PublicBookingModel model);
}
