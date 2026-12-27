using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sehatak.Application.Modules.Portfolio;
using Sehatak.Core.Enums;
using Sehatak.Core.Models;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Api.Controllers.Modules.Portfolio;

/// <summary>The published portfolio, to read. The page editor changes it.</summary>
[ApiController]
[Authorize]
[Route("api/portfolio-items")]
public class PortfolioItemController : ControllerBase
{
    private readonly IPortfolioItemService _service;

    public PortfolioItemController(IPortfolioItemService service)
    {
        _service = service;
    }

    [HttpGet("by-type")]
    public async Task<IActionResult> GetByType([FromQuery] PortfolioItemType type) =>
        Ok(ApiResponse<IEnumerable<PortfolioItemModel>>.Success(
            await _service.GetByDoctorAndTypeAsync((int)HttpContext.Items["DoctorId"]!, type)));
}
