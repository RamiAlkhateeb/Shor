namespace GlobalConnect.Domain.Models;

public class Appointment
{
    public int Id { get; set; }
    public int ProviderId { get; set; }
    public User Provider { get; set; } = null!;
    public int PatientId { get; set; }
    public User Patient { get; set; } = null!;
    public int AvailabilitySlotId { get; set; }
    public AvailabilitySlot AvailabilitySlot { get; set; } = null!;
    public DateTime StartUtc { get; set; }
    public DateTime EndUtc { get; set; }
    public AppointmentStatus Status { get; set; } = AppointmentStatus.AwaitingPayment;
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public DateTime? PaymentSubmittedUtc { get; set; }
    public DateTime? PaymentConfirmedUtc { get; set; }
    public DateTime? CancelledUtc { get; set; }
    public string? GoogleCalendarEventId { get; set; }
    public string? GoogleMeetUrl { get; set; }
    public string? CalendarSyncError { get; set; }
}
