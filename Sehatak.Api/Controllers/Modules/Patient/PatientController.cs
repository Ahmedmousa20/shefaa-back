using Microsoft.AspNetCore.Mvc;
using Sehatak.Api.Controllers.GenericBase;
using Sehatak.Application.Modules.Patient;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Api.Controllers.Modules.Patient;

[Route("api/patients")]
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
}
