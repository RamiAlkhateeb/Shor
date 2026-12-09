using GlobalConnect.Domain.Models;

namespace GlobalConnect.Application.Modules.Appointments.DTOs;

public class CreateAvailabilitySlotDto
{
    public DateTime StartUtc { get; set; }
    public DateTime EndUtc { get; set; }
}

public class AvailabilitySlotDto
{
    public int Id { get; set; }
    public DateTime StartUtc { get; set; }
    public DateTime EndUtc { get; set; }
}

public class CreateAppointmentDto
{
    public int AvailabilitySlotId { get; set; }
}

public class AppointmentDecisionDto
{
    public bool ConfirmPayment { get; set; }
}

public class AppointmentSummaryDto
{
    public int Id { get; set; }
    public int ProviderId { get; set; }
    public string ProviderName { get; set; } = string.Empty;
    public int PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public DateTime StartUtc { get; set; }
    public DateTime EndUtc { get; set; }
    public AppointmentStatus Status { get; set; }
    public string? GoogleMeetUrl { get; set; }
    public string? CalendarSyncError { get; set; }
    public string PaymentInstructions { get; set; } = string.Empty;
}

public class CalendarConnectionStatusDto
{
    public bool IsConnected { get; set; }
    public string CalendarId { get; set; } = "primary";
}
