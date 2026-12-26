using Microsoft.AspNetCore.Mvc;
using Sehatak.Api.Controllers.GenericBase;
using Sehatak.Application.Modules.Portfolio;
using Sehatak.Core.Enums;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Api.Controllers.Modules.Portfolio;

[Route("api/portfolio-items")]
public class PortfolioItemController : GenericBaseController<Core.Entities.PortfolioItem, PortfolioItemModel, IPortfolioItemService, BaseFilterParams>
{
    private readonly IPortfolioItemService _portfolioService;

    public PortfolioItemController(IPortfolioItemService service) : base(service)
    {
        _portfolioService = service;
    }

    [HttpGet("by-type")]
    public async Task<IActionResult> GetByType([FromQuery] PortfolioItemType type)
    {
        var result = await _portfolioService.GetByDoctorAndTypeAsync(GetDoctorId(), type);
        return Ok(ApiResponse<IEnumerable<PortfolioItemModel>>.Success(result));
    }
}
