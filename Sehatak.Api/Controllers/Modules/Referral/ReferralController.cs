using Microsoft.AspNetCore.Mvc;
using Sehatak.Api.Controllers.GenericBase;
using Sehatak.Application.Modules.Referral;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;

namespace Sehatak.Api.Controllers.Modules.Referral;

[Route("api/referrals")]
public class ReferralController : GenericBaseController<Core.Entities.Referral, ReferralModel, IReferralService, BaseFilterParams>
{
    public ReferralController(IReferralService service) : base(service) { }

    // Only the platform follows up on a referral and changes its status
    [HttpPut]
    public override Task<IActionResult> Put([FromBody] ReferralModel dto) => Task.FromResult<IActionResult>(Forbid());

    [HttpDelete("{id}")]
    public override Task<IActionResult> Delete(int id) => Task.FromResult<IActionResult>(Forbid());
}
