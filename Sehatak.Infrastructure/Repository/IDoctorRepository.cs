using Sehatak.Core.Entities;

namespace Sehatak.Infrastructure.Repository;

public interface IDoctorRepository : IGenericRepository<Doctor>
{
    /// <summary>The doctor with the specialty, qualifications and services, to read.</summary>
    Task<Doctor?> GetProfileAsync(int id);

    /// <summary>The same doctor, tracked, so changes to it are saved.</summary>
    Task<Doctor?> GetForUpdateAsync(int id);

    /// <summary>Everything the public page of an active doctor shows, to read.</summary>
    Task<Doctor?> GetPageAsync(string slug);
    Task<Doctor?> GetPageAsync(int id);

    /// <summary>The doctor with the published sections, texts and portfolio, tracked.</summary>
    Task<Doctor?> GetPageForUpdateAsync(int id);
}
