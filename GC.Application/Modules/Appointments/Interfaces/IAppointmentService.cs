using GlobalConnect.Application.Modules.Appointments.DTOs;

namespace GlobalConnect.Application.Modules.Appointments.Interfaces;

public interface IAppointmentService
{
    Task<List<AvailabilitySlotDto>> GetPublicAvailabilityAsync(int providerId);
    Task<List<AvailabilitySlotDto>> GetProviderAvailabilityAsync(int providerId);
    Task<AvailabilitySlotDto> CreateAvailabilityAsync(int providerId, CreateAvailabilitySlotDto dto);
    Task DeleteAvailabilityAsync(int providerId, int slotId);
    Task<AppointmentSummaryDto> CreateAppointmentAsync(int patientId, CreateAppointmentDto dto);
    Task MarkPaymentSubmittedAsync(int patientId, int appointmentId);
    Task DecidePaymentAsync(int providerId, int appointmentId, bool confirmPayment);
    Task RetryCalendarAsync(int providerId, int appointmentId);
    Task CancelPendingAppointmentAsync(int userId, int appointmentId);
    Task<List<AppointmentSummaryDto>> GetPatientScheduleAsync(int patientId);
    Task<List<AppointmentSummaryDto>> GetProviderScheduleAsync(int providerId);
}
