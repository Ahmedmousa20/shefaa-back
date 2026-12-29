using Sehatak.Application.Generic;
using Sehatak.Core.Enums;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;

namespace Sehatak.Application.Modules.Portfolio;

public interface IPortfolioItemService : IGenericService<Core.Entities.PortfolioItem, PortfolioItemModel, BaseFilterParams>
{
    Task<IEnumerable<PortfolioItemModel>> GetByDoctorAndTypeAsync(int doctorId, PortfolioItemType type);
    Task<IEnumerable<PortfolioItemModel>> GetByDoctorIdAsync(int doctorId);
}
