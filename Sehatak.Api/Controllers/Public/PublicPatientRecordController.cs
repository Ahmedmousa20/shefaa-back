using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Sehatak.Api.Filters;
using Sehatak.Application.Modules.Files;
using Sehatak.Application.Modules.PatientLink;
using Sehatak.Core.Models.Public;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Api.Controllers.Public;

/// <summary>The page that the QR code of a patient opens, without signing in. It only reads.</summary>
[ApiController]
[Route("api/public/patient-records/{token}")]
[AllowAnonymous]
[EnableRateLimiting(RateLimitPolicies.PublicRead)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class PublicPatientRecordController : ControllerBase
{
    private readonly IPatientLinkService _service;

    public PublicPatientRecordController(IPatientLinkService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<IActionResult> Open(string token) =>
        Ok(ApiResponse<PublicPatientRecordModel>.Success(await _service.OpenAsync(token)));

    [HttpGet("photos")]
    public async Task<IActionResult> GetPhoto(string token, [FromQuery] string name) =>
        ToResult(await _service.OpenPhotoAsync(token, name));

    [HttpGet("documents")]
    public async Task<IActionResult> GetDocumentFile(string token, [FromQuery] string name) =>
        ToResult(await _service.OpenDocumentFileAsync(token, name));

    private IActionResult ToResult(StoredFile? file) =>
        file == null ? NotFound() : File(file.Content, file.ContentType);
}
