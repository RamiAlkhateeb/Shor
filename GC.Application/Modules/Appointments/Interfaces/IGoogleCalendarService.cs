using GlobalConnect.Application.Modules.Appointments.DTOs;

namespace GlobalConnect.Application.Modules.Appointments.Interfaces;

public interface IGoogleCalendarService
{
    string GetAuthorizationUrl(int providerId);
    Task HandleAuthorizationCallbackAsync(string state, string code, CancellationToken cancellationToken = default);
    Task<CalendarConnectionStatusDto> GetConnectionStatusAsync(int providerId);
    Task<(string EventId, string MeetUrl)> CreateMeetingAsync(int appointmentId, CancellationToken cancellationToken = default);
}
