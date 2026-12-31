using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sehatak.Application.Modules.HumanCheck;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Api.Controllers.Public;

[ApiController]
[AllowAnonymous]
[Route("api/public/human-check")]
public class HumanCheckController(TurnstileOptions options) : ControllerBase
{
    /// <summary>The public key that the forms start the check with. Empty while the check is off.</summary>
    [HttpGet]
    public IActionResult GetSiteKey() => Ok(ApiResponse<string>.Success(options.SiteKey));
}
