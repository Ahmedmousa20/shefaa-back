using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Sehatak.Api.Controllers.GenericBase;
using Sehatak.Api.Filters;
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

    [HttpGet("me")]
    public async Task<IActionResult> GetProfile() =>
        Ok(ApiResponse<DoctorModel>.Success(await _doctorService.GetProfileAsync(GetDoctorId())));

    [HttpPut("slug")]
    public async Task<IActionResult> UpdateSlug([FromBody] UpdateSlugModel model) =>
        Ok(ApiResponse<string>.Success(await _doctorService.UpdateSlugAsync(GetDoctorId(), model.Slug)));

    [HttpPut("photo")]
    [EnableRateLimiting(RateLimitPolicies.Upload)]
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
