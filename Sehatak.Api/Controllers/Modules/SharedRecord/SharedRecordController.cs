using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sehatak.Application.Modules.Files;
using Sehatak.Application.Modules.SharedRecord;
using Sehatak.Core.Enums;
using Sehatak.Core.Models;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Api.Controllers.Modules.SharedRecord;

/// <summary>What a patient has with other doctors. For doctors only.</summary>
[ApiController]
[Route("api/patients/{patientId:int}/shared-record")]
[Authorize(Roles = nameof(UserRole.Doctor))]
public class SharedRecordController : ControllerBase
{
    private readonly ISharedRecordService _service;

    public SharedRecordController(ISharedRecordService service)
    {
        _service = service;
    }

    private int DoctorId => HttpContext.Items["DoctorId"] as int?
        ?? throw new UnauthorizedAccessException("Doctor ID not found in token.");

    /// <summary>Without the names of the other doctors.</summary>
    [HttpGet]
    public async Task<IActionResult> Open(int patientId) =>
        Ok(ApiResponse<SharedRecordModel>.Success(await _service.OpenAsync(DoctorId, patientId, withDoctorNames: false)));

    /// <summary>For the printed file, which goes to the patient and has an index of the doctors.</summary>
    [HttpGet("print")]
    public async Task<IActionResult> OpenToPrint(int patientId) =>
        Ok(ApiResponse<SharedRecordModel>.Success(await _service.OpenAsync(DoctorId, patientId, withDoctorNames: true)));

    [HttpGet("people")]
    public async Task<IActionResult> GetPeople(int patientId) =>
        Ok(ApiResponse<List<SharedPersonModel>>.Success(await _service.GetPeopleAsync(patientId)));

    [HttpPut("people")]
    public async Task<IActionResult> ConfirmPeople(int patientId, [FromBody] List<int> otherPatientIds)
    {
        await _service.ConfirmPeopleAsync(patientId, otherPatientIds);
        return Ok(ApiResponse<bool>.Success(true));
    }

    [HttpGet("photos")]
    public async Task<IActionResult> GetPhoto(int patientId, [FromQuery] string name) =>
        ToResult(await _service.OpenPhotoAsync(patientId, name));

    [HttpGet("documents")]
    public async Task<IActionResult> GetDocumentFile(int patientId, [FromQuery] string name) =>
        ToResult(await _service.OpenDocumentFileAsync(patientId, name));

    private IActionResult ToResult(StoredFile? file) =>
        file == null ? NotFound() : File(file.Content, file.ContentType);
}
