using Microsoft.Extensions.Logging;
using Sehatak.Application.Constants;
using Sehatak.Application.Modules.Subscription;
using Sehatak.Core.Common;
using Sehatak.Core.Entities;
using Sehatak.Core.Enums;
using Sehatak.Infrastructure.Repository;

namespace Sehatak.Application.Modules.WhatsApp;

public class WhatsAppNotifier(
    IWhatsAppMessageRepository repository,
    ISubscriptionService subscriptionService,
    IWhatsAppSender sender,
    ILogger<WhatsAppNotifier> logger) : IWhatsAppNotifier
{
    // Older bookings and visits get no late message, for example on the day WhatsApp is connected
    private static readonly TimeSpan Recent = TimeSpan.FromHours(24);

    public async Task SendDueAsync(CancellationToken cancellationToken)
    {
        if (!sender.IsConnected) return;

        var now = DateTime.UtcNow;
        var appointments = await repository.GetCandidatesAsync(ClinicClock.Today, now - Recent);
        var earlier = (await repository.GetByAppointmentsAsync(appointments.Select(a => a.Id).ToList())).ToLookup(m => m.FkAppointmentId);

        // A template that isn't approved stops its own kind only; the other kinds still go out
        var stopped = new HashSet<WhatsAppMessageType>();
        foreach (var clinic in appointments.GroupBy(a => a.FkDoctorId))
        {
            var due = clinic
                .Select(a => (Appointment: a, Type: GetDueType(a, earlier[a.Id].ToList(), now)))
                .Where(x => x.Type != null)
                .ToList();
            if (due.Count == 0) continue;

            var left = await GetMessagesLeftAsync(clinic.Key);
            foreach (var (appointment, type) in due.Take(left))
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!stopped.Contains(type!.Value) && !await SendAsync(appointment, type.Value)) stopped.Add(type.Value);
            }
        }
    }

    private static DateTime StartUtc(Core.Entities.Appointment appointment) =>
        ClinicClock.StartUtc(appointment.AppointmentDate).Add(appointment.TimeSlot.ToTimeSpan());

    private static WhatsAppMessageType? GetDueType(Core.Entities.Appointment appointment, List<WhatsAppMessage> earlier, DateTime now)
    {
        var start = StartUtc(appointment);
        // A booking that moved to another time gets its messages again
        bool Handled(WhatsAppMessageType type) => earlier.Any(m => m.MessageType == (int)type && m.AppointmentAt == start);
        // No reminder right after another message about the same booking
        bool Quiet(double hours) => !earlier.Any(m => m.CreationDate > now.AddHours(-hours));

        var changedAt = appointment.LastUpdateDate ?? appointment.CreationDate;
        if (appointment.Status == (int)AppointmentStatus.Completed)
            return changedAt >= now - Recent && !Handled(WhatsAppMessageType.FollowUp) ? WhatsAppMessageType.FollowUp : null;

        var untilStart = start - now;
        if (untilStart <= TimeSpan.Zero) return null;
        if (changedAt >= now - Recent && !Handled(WhatsAppMessageType.Confirmation) && !Handled(WhatsAppMessageType.Reminder)
            && !Handled(WhatsAppMessageType.ReminderSoon))
            return WhatsAppMessageType.Confirmation;
        if (untilStart <= TimeSpan.FromHours(24) && untilStart >= TimeSpan.FromHours(12)
            && !Handled(WhatsAppMessageType.Reminder) && Quiet(12))
            return WhatsAppMessageType.Reminder;
        if (untilStart <= TimeSpan.FromHours(2) && untilStart >= TimeSpan.FromMinutes(30)
            && !Handled(WhatsAppMessageType.ReminderSoon) && Quiet(2))
            return WhatsAppMessageType.ReminderSoon;
        return null;
    }

    private async Task<int> GetMessagesLeftAsync(int doctorId)
    {
        var usage = await subscriptionService.GetPlanLimitsUsageAsync(doctorId);
        if (usage == null || usage.IsExpired) return 0;
        return usage.WhatsAppMessages.Limit is { } limit ? Math.Max(limit - usage.WhatsAppMessages.Used, 0) : int.MaxValue;
    }

    /// <returns>False when this kind of message can't be sent now, so the rest of it waits for the next run.</returns>
    private async Task<bool> SendAsync(Core.Entities.Appointment appointment, WhatsAppMessageType type)
    {
        var (template, text, values) = WhatsAppTemplates.Fill(type, appointment);
        var message = new WhatsAppMessage
        {
            FkDoctorId = appointment.FkDoctorId,
            FkPatientId = appointment.FkPatientId,
            FkAppointmentId = appointment.Id,
            AppointmentAt = StartUtc(appointment),
            MessageType = (int)type,
            Content = text
        };
        // The row is written first, so a restart or a second server can't send the same message twice
        if (!await repository.TryClaimAsync(message)) return true;

        // Once it is on its way, stopping the server must not lose the answer
        var result = await sender.SendTemplateAsync(appointment.Patient!.Mobile, template, values, CancellationToken.None);
        if (result.Outcome == WhatsAppSendOutcome.TryLater)
        {
            await repository.ReleaseAsync(message);
            logger.LogError("WhatsApp can't send {Type} messages now: {Error}", type, result.Error);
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
}
