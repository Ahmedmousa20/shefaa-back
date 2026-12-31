using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sehatak.Application.Modules.Admin;
using Sehatak.Core.Enums;
using Sehatak.Core.Models.Admin;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Api.Controllers.Admin;

/// <summary>The subscription plans. A plan that doctors may be on is hidden instead of deleted.</summary>
[ApiController]
[Route("api/admin/plans")]
[Authorize(Roles = nameof(UserRole.Admin))]
public class AdminPlanController(IAdminPlanService planService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll() =>
        Ok(ApiResponse<List<AdminPlanModel>>.Success(await planService.GetAsync()));

    [HttpPost]
    public async Task<IActionResult> Post([FromBody] AdminPlanModel model) =>
        Ok(ApiResponse<AdminPlanModel>.Success(await planService.AddAsync(model)));

    [HttpPut]
    public async Task<IActionResult> Put([FromBody] AdminPlanModel model) =>
        Ok(ApiResponse<AdminPlanModel>.Success(await planService.UpdateAsync(model)));
}
