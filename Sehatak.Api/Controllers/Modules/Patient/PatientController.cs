using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sehatak.Api.Controllers.GenericBase;
using Sehatak.Api.Filters;
using Sehatak.Application.Modules.Patient;
using Sehatak.Core.Enums;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Api.Controllers.Modules.Patient;

[Route("api/patients")]
[AssistantAllowed]
public class PatientController : GenericBaseController<Core.Entities.Patient, PatientModel, IPatientService, PatientFilterParams>
{
    private readonly IPatientService _patientService;

    public PatientController(IPatientService service) : base(service)
    {
        _patientService = service;
    }

    [HttpGet]
    public override async Task<IActionResult> GetAll()
    {
        var result = await _patientService.GetAllFilteredAsync(new PatientFilterParams());
        return Ok(ApiResponse<IEnumerable<PatientModel>>.Success(result));
    }

    [HttpPost("search")]
    public async Task<IActionResult> Search([FromBody] PatientFilterParams filter)
    {
        var result = await _patientService.GetAllFilteredAsync(filter);
        return Ok(ApiResponse<IEnumerable<PatientModel>>.Success(result));
    }

    [HttpPut("{id}/chronic-diseases")]
    public async Task<IActionResult> UpdateChronicDiseases(int id, [FromBody] List<string> diseases)
    {
        await _patientService.UpdateChronicDiseasesAsync(id, diseases);
        return Ok(ApiResponse<bool>.Success(true));
    }

    [HttpPost]
    public override async Task<IActionResult> Post([FromBody] PatientModel dto) =>
        Ok(await _patientService.CreateAsync(dto, GetDoctorId()));

    [Authorize(Roles = nameof(UserRole.Doctor))]
    [HttpDelete("{id}")]
    public override Task<IActionResult> Delete(int id) => base.Delete(id);
}
