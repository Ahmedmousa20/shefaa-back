using Sehatak.Core.Enums;

namespace Sehatak.Core.Models;

public class VisitRequestModel
{
    public VisitRequestType RequestType { get; set; }
    public string Name { get; set; } = string.Empty;
}
