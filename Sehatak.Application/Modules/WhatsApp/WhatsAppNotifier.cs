using Microsoft.Extensions.Logging;
using Sehatak.Application.Modules.Automation;
using Sehatak.Application.Modules.Subscription;
using Sehatak.Core.Common;
using Sehatak.Core.Entities;
using Sehatak.Core.Enums;
using Sehatak.Infrastructure.Repository;

namespace Sehatak.Application.Modules.WhatsApp;

public class WhatsAppNotifier(
    IWhatsAppMessageRepository repository,
    IAutomationRuleRepository ruleRepository,
    IAutomationRuleService ruleService,
    ISubscriptionService subscriptionService,
    IWhatsAppSender sender,
    ILogger<WhatsAppNotifier> logger) : IWhatsAppNotifier
{
    // Older bookings and visits get no late message, for example on the day WhatsApp is connected
    private static readonly TimeSpan Recent = TimeSpan.FromHours(24);

    // Meta takes minutes or hours to approve a text, and 100 new ones an hour at most
    private static readonly TimeSpan TemplateCheckInterval = TimeSpan.FromMinutes(5);
    private const int TemplatesPerRun = 5;

    public async Task SendDueAsync(CancellationToken cancellationToken)
    {
        if (!sender.IsConnected) return;

        await ruleService.AddMissingDefaultsAsync();
        await SyncTemplatesAsync(cancellationToken);

        var rules = (await ruleRepository.GetSendableAsync()).ToLookup(r => r.FkDoctorId);
        if (rules.Count == 0) return;

        var now = DateTime.UtcNow;
        var longest = rules.SelectMany(r => r).Max(AutomationRuleService.TimeBefore);
        var appointments = await repository.GetCandidatesAsync(
            ClinicClock.Today, ClinicClock.Today.AddDays((int)longest.TotalDays + 1), now - Recent, rules.Select(r => r.Key).ToList());
        var earlier = (await repository.GetByAppointmentsAsync(appointments.Select(a => a.Id).ToList())).ToLookup(m => m.FkAppointmentId);

        // A text that can't be sent stops its own messages only; the others still go out
        var stopped = new HashSet<int>();
        foreach (var clinic in appointments.GroupBy(a => a.FkDoctorId))
        {
            var due = clinic.SelectMany(a => GetDueRules(a, rules[clinic.Key], earlier[a.Id].ToList(), now).Select(rule => (Appointment: a, Rule: rule))).ToList();
            if (due.Count == 0) continue;

            var left = await GetMessagesLeftAsync(clinic.Key);
            foreach (var (appointment, rule) in due.Take(left))
            {
                cancellationToken.ThrowIfCancellationRequested();
                var template = rule.FkLiveTemplateId!.Value;
                if (!stopped.Contains(template) && !await SendAsync(appointment, rule)) stopped.Add(template);
            }
        }
    }

    private async Task SyncTemplatesAsync(CancellationToken cancellationToken)
    {
        foreach (var template in await ruleRepository.GetTemplatesToCheckAsync(DateTime.UtcNow - TemplateCheckInterval, TemplatesPerRun))
        {
            var examples = template.Examples.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            var result = await sender.SubmitTemplateAsync(template.Name, template.Body, examples, cancellationToken);
            if (result.Status is not { } status)
            {
                logger.LogError("Meta can't be asked about the texts now: {Error}", result.Reason);
                return;
            }

            template.Status = (int)status;
            template.RejectionReason = result.Reason;
            template.LastCheckedAt = DateTime.UtcNow;
            await ruleRepository.SaveChangesAsync();
            if (status == WhatsAppTemplateStatus.Approved) await ruleRepository.UseApprovedTemplateAsync(template.Id);
        }
    }

    private static DateTime StartUtc(Core.Entities.Appointment appointment) =>
        ClinicClock.StartUtc(appointment.AppointmentDate).Add(appointment.TimeSlot.ToTimeSpan());

    private static List<AutomationRule> GetDueRules(
        Core.Entities.Appointment appointment, IEnumerable<AutomationRule> rules, List<WhatsAppMessage> earlier, DateTime now)
    {
        var start = StartUtc(appointment);
        var status = (AppointmentStatus)appointment.Status;
        if (status != AppointmentStatus.Completed && start <= now) return [];

        // A booking that moved to another time gets its messages again
        var aboutThisTime = earlier.Where(m => m.AppointmentAt == start).ToList();
        var open = rules.Where(r => aboutThisTime.All(m => m.FkAutomationRuleId != r.Id)).ToList();

        var changedAt = appointment.LastUpdateDate ?? appointment.CreationDate;
        List<AutomationRule> Of(AutomationTrigger trigger) => changedAt < now - Recent
            ? []
            : open.Where(r => r.Trigger == (int)trigger && changedAt >= r.ActiveSince).ToList();

        if (status == AppointmentStatus.Completed) return Of(AutomationTrigger.AfterVisit);
        if (status == AppointmentStatus.Pending) return Of(AutomationTrigger.BookingReceived);

        // After a reminder it is too late to confirm
        var confirmations = aboutThisTime.Any(m => m.MessageType == (int)WhatsAppMessageType.Reminder) ? [] : Of(AutomationTrigger.BookingConfirmed);
        if (confirmations.Count > 0) return confirmations;

        return open.Where(rule =>
        {
            if (rule.Trigger != (int)AutomationTrigger.BeforeAppointment) return false;
            // Not much later than its time, and not right after another message about the same booking
            var before = AutomationRuleService.TimeBefore(rule);
            return start - now <= before && start - now >= before / 2 && earlier.All(m => m.CreationDate <= now - before / 2);
        }).Take(1).ToList();
    }

    private async Task<int> GetMessagesLeftAsync(int doctorId)
    {
        var usage = await subscriptionService.GetPlanLimitsUsageAsync(doctorId);
        if (usage == null || usage.IsExpired) return 0;
        return usage.WhatsAppMessages.Limit is { } limit ? Math.Max(limit - usage.WhatsAppMessages.Used, 0) : int.MaxValue;
    }

    /// <returns>False when this text can't be sent now, so the rest of its messages wait for the next run.</returns>
    private async Task<bool> SendAsync(Core.Entities.Appointment appointment, AutomationRule rule)
    {
        var (text, values) = AutomationText.Fill(rule.LiveBody!, appointment);
        var message = new WhatsAppMessage
        {
            FkDoctorId = appointment.FkDoctorId,
            FkPatientId = appointment.FkPatientId,
            FkAppointmentId = appointment.Id,
            FkAutomationRuleId = rule.Id,
            AppointmentAt = StartUtc(appointment),
            MessageType = (int)TypeOf((AutomationTrigger)rule.Trigger),
            Content = text
        };
        // The row is written first, so a restart or a second server can't send the same message twice
        if (!await repository.TryClaimAsync(message)) return true;

        // Once it is on its way, stopping the server must not lose the answer
        var result = await sender.SendTemplateAsync(appointment.Patient!.Mobile, rule.LiveTemplate!.Name, values, CancellationToken.None);
        if (result.Outcome is WhatsAppSendOutcome.TryLater or WhatsAppSendOutcome.TemplateUnavailable)
        {
            await repository.ReleaseAsync(message);
            if (result.Outcome == WhatsAppSendOutcome.TemplateUnavailable)
                await ruleRepository.RecheckTemplateAsync(rule.FkLiveTemplateId!.Value);
            logger.LogError("WhatsApp can't send the text {Template} now: {Error}", rule.LiveTemplate.Name, result.Error);
            return false;
        }

        message.Status = result.Outcome == WhatsAppSendOutcome.Accepted ? "sent" : "failed";
        message.SentAt = result.Outcome == WhatsAppSendOutcome.Accepted ? DateTime.UtcNow : null;
        message.ProviderMessageId = result.MessageId;
        message.Error = result.Error;
        await repository.SaveChangesAsync();
        if (result.Outcome == WhatsAppSendOutcome.Refused)
            logger.LogWarning("WhatsApp message {Id} was refused: {Error}", message.Id, result.Error);
        return true;
    }

    private static WhatsAppMessageType TypeOf(AutomationTrigger trigger) => trigger switch
    {
        AutomationTrigger.BookingReceived => WhatsAppMessageType.Received,
        AutomationTrigger.BookingConfirmed => WhatsAppMessageType.Confirmation,
        AutomationTrigger.BeforeAppointment => WhatsAppMessageType.Reminder,
        _ => WhatsAppMessageType.FollowUp
    };
}
