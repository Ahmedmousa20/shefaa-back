using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Sehatak.Core.Entities.Base;

namespace Sehatak.Core.Entities;

/// <summary>An event of a booking and the WhatsApp message that follows it.</summary>
[Table("automation_rules")]
public class AutomationRule : TransactionEntityBase
{
    [Column("fk_doctor_id")]
    public int FkDoctorId { get; set; }

    [MaxLength(100)]
    [Column("name")]
    public string Name { get; set; } = null!;

    /// <summary>The rule works only for bookings of this type.</summary>
    [Column("visit_type")]
    public int VisitType { get; set; } // 0=Consultation, 1=FollowUp

    [Column("trigger")]
    public int Trigger { get; set; } // 0=BookingReceived, 1=BookingConfirmed, 2=BeforeAppointment, 3=AfterVisit

    /// <summary>How long before the appointment. Null for the other events.</summary>
    [Column("offset_value")]
    public int? OffsetValue { get; set; }

    [Column("offset_unit")]
    public int? OffsetUnit { get; set; } // 0=Minute, 1=Hour, 2=Day

    /// <summary>Null when the rule is off. Events from before it was turned on get no message.</summary>
    [Column("active_since")]
    public DateTime? ActiveSince { get; set; }

    /// <summary>The text as the clinic wrote it, with {patient}, {date} and the like.</summary>
    [Column("body")]
    public string Body { get; set; } = null!;

    [Column("fk_template_id")]
    public int FkTemplateId { get; set; }

    /// <summary>The last text that Meta approved. It is the one that is sent until the new one is approved.</summary>
    [Column("live_body")]
    public string? LiveBody { get; set; }

    [Column("fk_live_template_id")]
    public int? FkLiveTemplateId { get; set; }

    // Navigation
    [ForeignKey("FkDoctorId")]
    public Doctor? Doctor { get; set; }

    [ForeignKey("FkTemplateId")]
    public WhatsAppTemplate? Template { get; set; }

    [ForeignKey("FkLiveTemplateId")]
    public WhatsAppTemplate? LiveTemplate { get; set; }
}
