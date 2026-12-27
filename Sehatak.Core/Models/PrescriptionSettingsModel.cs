using System.ComponentModel.DataAnnotations;
using Sehatak.Core.Enums;

namespace Sehatak.Core.Models;

public class PrescriptionSettingsModel
{
    /// <summary>The choice a new prescription starts with.</summary>
    [EnumDataType(typeof(PrescriptionBranding))]
    public PrescriptionBranding BrandingType { get; set; } = PrescriptionBranding.Doctor;
}
