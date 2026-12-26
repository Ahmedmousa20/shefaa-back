using Microsoft.AspNetCore.Mvc;
using Sehatak.Api.Controllers.GenericBase;
using Sehatak.Application.Modules.Visit;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;

namespace Sehatak.Api.Controllers.Modules.Visit;

[Route("api/visits")]
public class VisitController : GenericBaseController<Core.Entities.Visit, VisitModel, IVisitService, BaseFilterParams>
{
    public VisitController(IVisitService service) : base(service) { }
}
