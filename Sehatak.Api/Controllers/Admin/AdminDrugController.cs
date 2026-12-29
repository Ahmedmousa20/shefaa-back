using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sehatak.Application.Modules.Drug;
using Sehatak.Core.Enums;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Core.Models.Admin;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Api.Controllers.Admin;

/// <summary>The drug list that all the clinics share.</summary>
[ApiController]
[Route("api/admin/drugs")]
[Authorize(Roles = nameof(UserRole.Admin))]
public class AdminDrugController(IDrugService drugService, IDrugImportService importService) : ControllerBase
{
    private const int MaxFileSize = 20 * 1024 * 1024;

    [HttpPost("GetWithPaging")]
    public async Task<IActionResult> GetWithPaging(
        [FromBody] PagingAndSortingParams pagingParams, [FromQuery] DrugFilterParams filter) =>
        Ok(ApiResponse<PaginatedResult<DrugModel>>.Success(await drugService.GetAllWithPagingAsync(pagingParams, filter)));

    [HttpGet("status")]
    public async Task<IActionResult> GetStatus() =>
        Ok(ApiResponse<DrugCatalogStatusModel>.Success(await importService.GetStatusAsync()));

    [HttpPut("{id}/active")]
    public async Task<IActionResult> SetActive(int id, [FromBody] SetActiveModel model)
    {
        await drugService.SetActiveAsync(id, model.IsActive!.Value);
        return Ok(ApiResponse<bool>.Success(true));
    }

    [HttpPost("import")]
    [RequestSizeLimit(MaxFileSize)]
    public async Task<IActionResult> Import(IFormFile file)
    {
        await using var content = file.OpenReadStream();
        return Ok(ApiResponse<DrugImportModel>.Success(await importService.ImportAsync(content, Path.GetFileName(file.FileName))));
    }

    /// <summary>Updates the list from the online source now, without waiting for its day.</summary>
    [HttpPost("import-from-source")]
    public async Task<IActionResult> ImportFromSource() =>
        Ok(ApiResponse<DrugImportModel>.Success(await importService.ImportFromSourceAsync()));
}
