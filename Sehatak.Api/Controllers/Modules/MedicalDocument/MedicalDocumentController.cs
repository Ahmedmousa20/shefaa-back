using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Sehatak.Api.Filters;
using Sehatak.Application.Modules.Files;
using Sehatak.Application.Modules.MedicalDocument;
using Sehatak.Core.Models;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Api.Controllers.Modules.MedicalDocument;

/// <summary>
/// The papers of the patients. Assistants add them and see them, but not the photos of the clinic's own
/// prescriptions, which are kept elsewhere. Only the doctor changes and deletes.
/// </summary>
[ApiController]
[Route("api/medical-documents")]
[Authorize]
public class MedicalDocumentController : ControllerBase
{
    private readonly IMedicalDocumentService _service;
    private readonly IClinicFileService _files;

    public MedicalDocumentController(IMedicalDocumentService service, IClinicFileService files)
    {
        _service = service;
        _files = files;
    }

    private int DoctorId => HttpContext.Items["DoctorId"] as int?
        ?? throw new UnauthorizedAccessException("Doctor ID not found in token.");

    private int? AssistantId => int.TryParse(User.FindFirst("AssistantId")?.Value, out var id) ? id : null;

    [HttpGet("by-patient/{patientId:int}")]
    [AssistantAllowed]
    public async Task<IActionResult> GetByPatient(int patientId) =>
        Ok(ApiResponse<List<MedicalDocumentModel>>.Success(await _service.GetByPatientAsync(patientId)));

    [HttpPost]
    [AssistantAllowed]
    public async Task<IActionResult> Add([FromBody] MedicalDocumentModel model) =>
        Ok(ApiResponse<MedicalDocumentModel>.Success(await _service.AddAsync(DoctorId, AssistantId, model)));

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] MedicalDocumentModel model) =>
        Ok(ApiResponse<MedicalDocumentModel>.Success(await _service.UpdateAsync(DoctorId, id, model)));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        await _service.DeleteAsync(id);
        return Ok(ApiResponse<bool>.Success(true));
    }

    /// <summary>Uploads a picture or PDF. The name it returns is saved with the document.</summary>
    [HttpPost("files")]
    [AssistantAllowed]
    [EnableRateLimiting(RateLimitPolicies.Upload)]
    public async Task<IActionResult> UploadFile(IFormFile file)
    {
        await using var content = file.OpenReadStream();
        return Ok(ApiResponse<string>.Success(await _files.SaveAsync(ClinicFolders.Documents, DoctorId, content)));
    }

    /// <summary>Looks only in the folder of the signed-in user's clinic.</summary>
    [HttpGet("files")]
    [AssistantAllowed]
    public async Task<IActionResult> GetFile([FromQuery] string name)
    {
        var file = await _files.OpenAsync(ClinicFolders.Documents, DoctorId, name);
        return file == null ? NotFound() : File(file.Content, file.ContentType);
    }
}
