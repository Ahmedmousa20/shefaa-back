using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sehatak.Application.Modules.PatientLink;
using Sehatak.Core.Enums;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Api.Controllers.Modules.Patient;

/// <summary>The link inside the QR code of a patient. Assistants don't get it, because it opens the prescriptions.</summary>
[ApiController]
[Route("api/patients/{patientId:int}/access-link")]
[Authorize(Roles = nameof(UserRole.Doctor))]
public class PatientLinkController : ControllerBase
{
    private readonly IPatientLinkService _service;

    public PatientLinkController(IPatientLinkService service)
    {
        _service = service;
    }

    private int DoctorId => HttpContext.Items["DoctorId"] as int?
        ?? throw new UnauthorizedAccessException("Doctor ID not found in token.");

    [HttpGet]
    public async Task<IActionResult> Get(int patientId) =>
        Ok(ApiResponse<string>.Success(await _service.GetTokenAsync(DoctorId, patientId)));

    [HttpPost("regenerate")]
    public async Task<IActionResult> Regenerate(int patientId) =>
        Ok(ApiResponse<string>.Success(await _service.RegenerateAsync(DoctorId, patientId)));
}
