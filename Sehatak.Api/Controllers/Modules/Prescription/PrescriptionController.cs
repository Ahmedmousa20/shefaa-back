using Microsoft.AspNetCore.Mvc;
using Sehatak.Api.Controllers.GenericBase;
using Sehatak.Application.Modules.Prescription;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;

namespace Sehatak.Api.Controllers.Modules.Prescription;

[Route("api/prescriptions")]
public class PrescriptionController : GenericBaseController<Core.Entities.Prescription, PrescriptionModel, IPrescriptionService, BaseFilterParams>
{
    public PrescriptionController(IPrescriptionService service) : base(service) { }
}
