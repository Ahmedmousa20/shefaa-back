using Microsoft.AspNetCore.Mvc;
using Sehatak.Api.Controllers.GenericBase;
using Sehatak.Application.Modules.Visit;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Api.Controllers.Modules.Visit;

/// <summary>Medical notes and prescriptions, for the doctor only. POST and PUT both save the visit of an appointment.</summary>
[Route("api/visits")]
public class VisitController : GenericBaseController<Core.Entities.Visit, VisitModel, IVisitService, BaseFilterParams>
{
    private readonly IVisitService _visitService;

    public VisitController(IVisitService service) : base(service)
    {
        _visitService = service;
    }

    [HttpGet("by-patient/{patientId}")]
    public async Task<IActionResult> GetByPatient(int patientId) =>
        Ok(ApiResponse<IEnumerable<VisitModel>>.Success(await _visitService.GetByPatientIdAsync(patientId)));

    // A medical record is corrected, not deleted
    [HttpDelete("{id}")]
    public override Task<IActionResult> Delete(int id) => Task.FromResult<IActionResult>(Forbid());
}
