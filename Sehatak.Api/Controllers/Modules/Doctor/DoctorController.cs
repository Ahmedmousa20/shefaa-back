using Microsoft.AspNetCore.Mvc;
using Sehatak.Api.Controllers.GenericBase;
using Sehatak.Application.Modules.Doctor;
using Sehatak.Application.Modules.Files;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Api.Controllers.Modules.Doctor;

[Route("api/doctors")]
public class DoctorController : GenericBaseController<Core.Entities.Doctor, DoctorModel, IDoctorService, DoctorFilterParams>
{
    private static readonly ImageRules PhotoRules = new(4 * 1024 * 1024, AllowWebP: true, IsPrivate: false);

    private readonly IDoctorService _doctorService;
    private readonly IFileStorageService _fileStorage;

    public DoctorController(IDoctorService service, IFileStorageService fileStorage) : base(service)
    {
        _doctorService = service;
        _fileStorage = fileStorage;
    }

    [HttpGet("qualifications")]
    public async Task<IActionResult> GetQualifications()
    {
        var result = await _doctorService.GetQualificationsAsync(GetDoctorId());
        return Ok(ApiResponse<IEnumerable<string>>.Success(result));
    }

    [HttpPut("qualifications")]
    public async Task<IActionResult> UpdateQualifications([FromBody] List<string> qualifications)
    {
        await _doctorService.UpdateQualificationsAsync(GetDoctorId(), qualifications);
        return Ok(ApiResponse<bool>.Success(true));
    }

    [HttpGet("services")]
    public async Task<IActionResult> GetServices()
    {
        var result = await _doctorService.GetServicesAsync(GetDoctorId());
        return Ok(ApiResponse<IEnumerable<string>>.Success(result));
    }

    [HttpPut("services")]
    public async Task<IActionResult> UpdateServices([FromBody] List<string> services)
    {
        await _doctorService.UpdateServicesAsync(GetDoctorId(), services);
        return Ok(ApiResponse<bool>.Success(true));
    }

    [HttpPut("photo")]
    public async Task<IActionResult> UpdatePhoto(IFormFile file)
    {
        await using var content = file.OpenReadStream();
        var photoUrl = await _fileStorage.SaveImageAsync(content, $"doctors/{GetDoctorId()}", PhotoRules);
        await _doctorService.UpdateProfilePhotoAsync(GetDoctorId(), photoUrl);
        return Ok(ApiResponse<string>.Success(photoUrl));
    }

    // Accounts are created by the sign-up and closed by the platform admin.
    [HttpPost]
    public override Task<IActionResult> Post([FromBody] DoctorModel dto) => Task.FromResult<IActionResult>(Forbid());

    [HttpDelete("{id}")]
    public override Task<IActionResult> Delete(int id) => Task.FromResult<IActionResult>(Forbid());
}
