using System.Data;
using System.Linq.Expressions;
using GlobalConnect.Application.Modules.Appointments.DTOs;
using GlobalConnect.Application.Modules.Appointments.Interfaces;
using GlobalConnect.Domain.Models;
using GlobalConnect.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace GlobalConnect.Infrastructure.Services;

public class AppointmentService(
    GlobalConnectDbContext context,
    IGoogleCalendarService googleCalendarService) : IAppointmentService
{
    public Task<List<AvailabilitySlotDto>> GetPublicAvailabilityAsync(int providerId) =>
        context.AvailabilitySlots
            .Where(s => s.ProviderId == providerId && !s.IsReserved && s.StartUtc > DateTime.UtcNow)
            .OrderBy(s => s.StartUtc)
            .Select(ToSlotDto())
            .ToListAsync();

    public Task<List<AvailabilitySlotDto>> GetProviderAvailabilityAsync(int providerId) =>
        context.AvailabilitySlots.Where(s => s.ProviderId == providerId)
            .OrderBy(s => s.StartUtc).Select(ToSlotDto()).ToListAsync();

    public async Task<AvailabilitySlotDto> CreateAvailabilityAsync(int providerId, CreateAvailabilitySlotDto dto)
    {
        if (dto.StartUtc.Kind == DateTimeKind.Unspecified || dto.EndUtc.Kind == DateTimeKind.Unspecified ||
            dto.StartUtc >= dto.EndUtc || dto.StartUtc <= DateTime.UtcNow)
            throw new InvalidOperationException("Availability must be a future UTC time range.");

        var overlaps = await context.AvailabilitySlots.AnyAsync(s => s.ProviderId == providerId &&
            s.StartUtc < dto.EndUtc && dto.StartUtc < s.EndUtc);
        if (overlaps) throw new InvalidOperationException("Availability overlaps an existing slot.");

        var slot = new AvailabilitySlot { ProviderId = providerId, StartUtc = dto.StartUtc, EndUtc = dto.EndUtc };
        context.AvailabilitySlots.Add(slot);
        await context.SaveChangesAsync();
        return new AvailabilitySlotDto { Id = slot.Id, StartUtc = slot.StartUtc, EndUtc = slot.EndUtc };
    }

    public async Task DeleteAvailabilityAsync(int providerId, int slotId)
    {
        var slot = await context.AvailabilitySlots.SingleOrDefaultAsync(s => s.Id == slotId && s.ProviderId == providerId)
            ?? throw new KeyNotFoundException("Availability slot not found.");
        if (slot.IsReserved) throw new InvalidOperationException("A reserved slot cannot be deleted.");
        context.AvailabilitySlots.Remove(slot);
        await context.SaveChangesAsync();
    }

    public async Task<AppointmentSummaryDto> CreateAppointmentAsync(int patientId, CreateAppointmentDto dto)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var slot = await context.AvailabilitySlots.Include(s => s.Provider)
            .SingleOrDefaultAsync(s => s.Id == dto.AvailabilitySlotId)
            ?? throw new KeyNotFoundException("Availability slot not found.");
        if (slot.IsReserved || slot.StartUtc <= DateTime.UtcNow)
            throw new InvalidOperationException("This availability slot is no longer available.");
        if (!slot.Provider.IsActive || slot.Provider.Role != UserRoles.Provider)
            throw new InvalidOperationException("This provider is unavailable.");

        slot.IsReserved = true;
        var appointment = new Appointment
        {
            ProviderId = slot.ProviderId,
            PatientId = patientId,
            AvailabilitySlotId = slot.Id,
            StartUtc = slot.StartUtc,
            EndUtc = slot.EndUtc
        };
        context.Appointments.Add(appointment);
        await context.SaveChangesAsync();
        await transaction.CommitAsync();
        return await GetSummaryAsync(appointment.Id);
    }

    public async Task MarkPaymentSubmittedAsync(int patientId, int appointmentId)
    {
        var appointment = await context.Appointments.SingleOrDefaultAsync(a => a.Id == appointmentId && a.PatientId == patientId)
            ?? throw new KeyNotFoundException("Appointment not found.");
        if (appointment.Status != AppointmentStatus.AwaitingPayment)
            throw new InvalidOperationException("Payment can no longer be submitted for this appointment.");
        appointment.Status = AppointmentStatus.PaymentSubmitted;
        appointment.PaymentSubmittedUtc = DateTime.UtcNow;
        await context.SaveChangesAsync();
    }

    public async Task DecidePaymentAsync(int providerId, int appointmentId, bool confirmPayment)
    {
        var appointment = await context.Appointments.Include(a => a.AvailabilitySlot)
            .SingleOrDefaultAsync(a => a.Id == appointmentId && a.ProviderId == providerId)
            ?? throw new KeyNotFoundException("Appointment not found.");
        if (appointment.Status != AppointmentStatus.PaymentSubmitted)
            throw new InvalidOperationException("Only submitted payments can be decided.");

        if (!confirmPayment)
        {
            appointment.Status = AppointmentStatus.PaymentRejected;
            appointment.AvailabilitySlot.IsReserved = false;
            await context.SaveChangesAsync();
            return;
        }

        appointment.Status = AppointmentStatus.CalendarPending;
        appointment.PaymentConfirmedUtc = DateTime.UtcNow;
        appointment.CalendarSyncError = null;
        await context.SaveChangesAsync();
        await CreateMeetingAndConfirmAsync(appointmentId);
    }

    public async Task RetryCalendarAsync(int providerId, int appointmentId)
    {
        var appointment = await context.Appointments.SingleOrDefaultAsync(a => a.Id == appointmentId && a.ProviderId == providerId)
            ?? throw new KeyNotFoundException("Appointment not found.");
        if (appointment.Status != AppointmentStatus.CalendarPending)
            throw new InvalidOperationException("This appointment does not need calendar provisioning.");
        await CreateMeetingAndConfirmAsync(appointmentId);
    }

    public async Task CancelPendingAppointmentAsync(int userId, int appointmentId)
    {
        var appointment = await context.Appointments.Include(a => a.AvailabilitySlot)
            .SingleOrDefaultAsync(a => a.Id == appointmentId && (a.PatientId == userId || a.ProviderId == userId))
            ?? throw new KeyNotFoundException("Appointment not found.");
        if (appointment.Status is AppointmentStatus.Confirmed or AppointmentStatus.PaymentRejected or AppointmentStatus.Cancelled)
            throw new InvalidOperationException("Only pending appointments can be cancelled.");
        appointment.Status = AppointmentStatus.Cancelled;
        appointment.CancelledUtc = DateTime.UtcNow;
        appointment.AvailabilitySlot.IsReserved = false;
        await context.SaveChangesAsync();
    }

    public Task<List<AppointmentSummaryDto>> GetPatientScheduleAsync(int patientId) =>
        context.Appointments.Where(a => a.PatientId == patientId).OrderByDescending(a => a.StartUtc)
            .Select(ToSummaryDto()).ToListAsync();

    public Task<List<AppointmentSummaryDto>> GetProviderScheduleAsync(int providerId) =>
        context.Appointments.Where(a => a.ProviderId == providerId).OrderByDescending(a => a.StartUtc)
            .Select(ToSummaryDto()).ToListAsync();

    private async Task CreateMeetingAndConfirmAsync(int appointmentId)
    {
        try
        {
            var meeting = await googleCalendarService.CreateMeetingAsync(appointmentId);
            var appointment = await context.Appointments.FindAsync(appointmentId)
                ?? throw new KeyNotFoundException("Appointment not found.");
            appointment.GoogleCalendarEventId = meeting.EventId;
            appointment.GoogleMeetUrl = meeting.MeetUrl;
            appointment.CalendarSyncError = null;
            appointment.Status = AppointmentStatus.Confirmed;
            await context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            var appointment = await context.Appointments.FindAsync(appointmentId);
            if (appointment is not null)
            {
                appointment.Status = AppointmentStatus.CalendarPending;
                appointment.CalendarSyncError = ex.Message;
                await context.SaveChangesAsync();
            }
            throw new InvalidOperationException("Payment was recorded, but the Google Meet link could not be created. Connect your calendar and retry.");
        }
    }

    private async Task<AppointmentSummaryDto> GetSummaryAsync(int appointmentId) =>
        await context.Appointments.Where(a => a.Id == appointmentId).Select(ToSummaryDto()).SingleAsync();

    private static Expression<Func<AvailabilitySlot, AvailabilitySlotDto>> ToSlotDto() => s => new AvailabilitySlotDto
    {
        Id = s.Id, StartUtc = s.StartUtc, EndUtc = s.EndUtc
    };

    private static Expression<Func<Appointment, AppointmentSummaryDto>> ToSummaryDto() => a => new AppointmentSummaryDto
    {
        Id = a.Id, ProviderId = a.ProviderId, ProviderName = a.Provider.Name,
        PatientId = a.PatientId, PatientName = a.Patient.Name,
        StartUtc = a.StartUtc, EndUtc = a.EndUtc, Status = a.Status,
        GoogleMeetUrl = a.GoogleMeetUrl, CalendarSyncError = a.CalendarSyncError,
        PaymentInstructions = a.Provider.PaymentInstructions
    };
}
