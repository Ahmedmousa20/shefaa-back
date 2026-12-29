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

    [HttpPut]
    public override Task<IActionResult> Put([FromBody] PatientModel dto)
    {
        dto.FkDoctorId = GetDoctorId();
        return base.Put(dto);
    }

    [HttpPost]
    public override async Task<IActionResult> Post([FromBody] PatientModel dto) =>
        Ok(await _patientService.CreateAsync(dto, GetDoctorId()));

    [HttpGet("by-mobile")]
    public async Task<IActionResult> GetByMobile([FromQuery] string mobile) =>
        Ok(ApiResponse<List<PatientModel>>.Success(await _patientService.GetByMobileAsync(mobile, GetDoctorId())));

    [Authorize(Roles = nameof(UserRole.Doctor))]
    [HttpDelete("{id}")]
    public override Task<IActionResult> Delete(int id) => base.Delete(id);
}
