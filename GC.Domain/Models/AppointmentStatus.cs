namespace GlobalConnect.Domain.Models;

public enum AppointmentStatus
{
    AwaitingPayment = 0,
    PaymentSubmitted = 1,
    CalendarPending = 2,
    Confirmed = 3,
    PaymentRejected = 4,
    Cancelled = 5
}
