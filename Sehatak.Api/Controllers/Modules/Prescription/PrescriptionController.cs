using Microsoft.AspNetCore.Mvc;
using Sehatak.Api.Controllers.GenericBase;
using Sehatak.Application.Modules.Prescription;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Api.Controllers.Modules.Prescription;

/// <summary>Read only: a prescription is written with its visit, which checks the appointment and the patient.</summary>
[Route("api/prescriptions")]
public class PrescriptionController : GenericBaseController<Core.Entities.Prescription, PrescriptionModel, IPrescriptionService, BaseFilterParams>
{
    public PrescriptionController(IPrescriptionService service) : base(service) { }

    [HttpGet("{id}/changes")]
    public async Task<IActionResult> GetChanges(int id) =>
        Ok(ApiResponse<IEnumerable<PrescriptionChangeModel>>.Success(await _service.GetChangesAsync(id)));

    [HttpPost]
    public override Task<IActionResult> Post([FromBody] PrescriptionModel dto) => Task.FromResult<IActionResult>(Forbid());

    [HttpPut]
    public override Task<IActionResult> Put([FromBody] PrescriptionModel dto) => Task.FromResult<IActionResult>(Forbid());

    [HttpDelete("{id}")]
    public override Task<IActionResult> Delete(int id) => Task.FromResult<IActionResult>(Forbid());
}
