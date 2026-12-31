using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Sehatak.Api.Controllers.GenericBase;
using Sehatak.Api.Filters;
using Sehatak.Application.Modules.Files;
using Sehatak.Application.Modules.Prescription;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Api.Controllers.Modules.Prescription;

/// <summary>Read only: a prescription is written with its visit, which checks the appointment and the patient.</summary>
[Route("api/prescriptions")]
public class PrescriptionController : GenericBaseController<Core.Entities.Prescription, PrescriptionModel, IPrescriptionService, BaseFilterParams>
{
    private readonly IClinicFileService _files;

    public PrescriptionController(IPrescriptionService service, IClinicFileService files) : base(service)
    {
        _files = files;
    }

    private int DoctorId => HttpContext.Items["DoctorId"] as int?
        ?? throw new UnauthorizedAccessException("Doctor ID not found in token.");

    /// <summary>Uploads a picture or PDF of a paper prescription. The name it returns is saved with the visit.</summary>
    [HttpPost("photos")]
    [EnableRateLimiting(RateLimitPolicies.Upload)]
    public async Task<IActionResult> UploadPhoto(IFormFile file)
    {
        await using var content = file.OpenReadStream();
        return Ok(ApiResponse<string>.Success(await _files.SaveAsync(ClinicFolders.Medical, DoctorId, content)));
    }

    /// <summary>Looks only in the folder of the signed-in doctor's clinic.</summary>
    [HttpGet("photos")]
    public async Task<IActionResult> GetPhoto([FromQuery] string name)
    {
        var file = await _files.OpenAsync(ClinicFolders.Medical, DoctorId, name);
        return file == null ? NotFound() : File(file.Content, file.ContentType);
    }

    [HttpGet("{id}/changes")]
    public async Task<IActionResult> GetChanges(int id) =>
        Ok(ApiResponse<IEnumerable<PrescriptionChangeModel>>.Success(await _service.GetChangesAsync(id)));

    [HttpPost]
    public override Task<IActionResult> Post([FromBody] PrescriptionModel dto) => Task.FromResult<IActionResult>(Forbid());

    [HttpPut]
    public override Task<IActionResult> Put([FromBody] PrescriptionModel dto) => Task.FromResult<IActionResult>(Forbid());

    [HttpDelete("{id}")]
    public override Task<IActionResult> Delete(int id) => Task.FromResult<IActionResult>(Forbid());
}
