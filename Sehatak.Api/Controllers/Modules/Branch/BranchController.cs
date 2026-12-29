using Microsoft.AspNetCore.Mvc;
using Sehatak.Api.Controllers.GenericBase;
using Sehatak.Api.Filters;
using Sehatak.Application.Modules.Branch;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Api.Controllers.Modules.Branch;

[Route("api/branches")]
public class BranchController : GenericBaseController<Core.Entities.Branch, BranchModel, IBranchService, BranchFilterParams>
{
    private readonly IBranchService _branchService;

    public BranchController(IBranchService service) : base(service)
    {
        _branchService = service;
    }

    // Assistants need the branches to book, but can't change them
    [AssistantAllowed]
    [HttpGet]
    public override async Task<IActionResult> GetAll()
    {
        var result = await _branchService.GetByDoctorIdAsync(GetDoctorId());
        return Ok(ApiResponse<IEnumerable<BranchModel>>.Success(result));
    }

    [HttpPost]
    public override async Task<IActionResult> Post([FromBody] BranchModel dto)
    {
        var result = await _branchService.CreateWithWorkingDaysAsync(dto, GetDoctorId());
        return Ok(result);
    }

    [HttpPut]
    public override async Task<IActionResult> Put([FromBody] BranchModel dto)
    {
        var result = await _branchService.UpdateWithWorkingDaysAsync(dto);
        return Ok(result);
    }
}
