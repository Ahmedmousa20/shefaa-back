using Microsoft.AspNetCore.Mvc;
using Sehatak.Api.Controllers.GenericBase;
using Sehatak.Application.Modules.Doctor;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Api.Controllers.Modules.Doctor;

[Route("api/doctors")]
public class DoctorController : GenericBaseController<Core.Entities.Doctor, DoctorModel, IDoctorService, DoctorFilterParams>
{
    private readonly IDoctorService _doctorService;

    public DoctorController(IDoctorService service) : base(service)
    {
        _doctorService = service;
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
        if (file == null || file.Length == 0)
            return BadRequest(ApiResponse<string>.Fail("COMMON.FILE_REQUIRED", "Photo file is required."));

        if (file.Length > 4 * 1024 * 1024)
            return BadRequest(ApiResponse<string>.Fail("COMMON.FILE_TOO_LARGE", "Photo must be under 4 MB."));

        var allowedTypes = new[] { "image/jpeg", "image/png", "image/webp" };
        if (!allowedTypes.Contains(file.ContentType))
            return BadRequest(ApiResponse<string>.Fail("COMMON.INVALID_FILE_TYPE", "Only JPG, PNG, and WebP are allowed."));

        var fileName = $"doctors/{GetDoctorId()}/{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
        var uploadsPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
        var filePath = Path.Combine(uploadsPath, fileName);

        Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);

        using var stream = new FileStream(filePath, FileMode.Create);
        await file.CopyToAsync(stream);

        var photoUrl = $"/uploads/{fileName}";
        await _doctorService.UpdateProfilePhotoAsync(GetDoctorId(), photoUrl);

        return Ok(ApiResponse<string>.Success(photoUrl));
    }
}
