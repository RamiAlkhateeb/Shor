namespace Shor.Blazor.Client.Models;

public enum AppointmentStatus { AwaitingPayment, PaymentSubmitted, CalendarPending, Confirmed, PaymentRejected, Cancelled }

public class AuthResponseDto
{
    public string Email { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
}

public class ProviderProfileDto : ProviderSummaryDto
{
    public string Bio { get; set; } = string.Empty;
    public string PaymentInstructions { get; set; } = string.Empty;
}

public class AvailabilitySlotDto
{
    public int Id { get; set; }
    public DateTime StartUtc { get; set; }
    public DateTime EndUtc { get; set; }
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

public class RegisterRequestDto
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsProvider { get; set; }
}

public class LoginRequestDto
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class ProviderAdminDto : ProviderProfileDto
{
    public bool IsActive { get; set; }
    public string Email { get; set; } = string.Empty;
}
