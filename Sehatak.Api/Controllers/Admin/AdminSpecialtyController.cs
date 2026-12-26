using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sehatak.Api.Controllers.GenericBase;
using Sehatak.Application.Modules.Lookup;
using Sehatak.Core.Entities.Lookup;
using Sehatak.Core.Enums;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;

namespace Sehatak.Api.Controllers.Admin;

[Route("api/admin/specialties")]
[Authorize(Roles = nameof(UserRole.Admin))]
public class AdminSpecialtyController : GenericBaseController<Specialty, SpecialtyModel, ISpecialtyService, SpecialtyFilterParams>
{
    public AdminSpecialtyController(ISpecialtyService service) : base(service) { }

    // Doctors refer to these rows, so they are deactivated instead of deleted
    [HttpDelete("{id}")]
    public override Task<IActionResult> Delete(int id) =>
        Task.FromResult<IActionResult>(StatusCode(StatusCodes.Status405MethodNotAllowed));
}
