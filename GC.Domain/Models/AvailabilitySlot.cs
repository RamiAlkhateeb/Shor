namespace GlobalConnect.Domain.Models;

public class AvailabilitySlot
{
    public int Id { get; set; }
    public int ProviderId { get; set; }
    public User Provider { get; set; } = null!;
    public DateTime StartUtc { get; set; }
    public DateTime EndUtc { get; set; }
    public bool IsReserved { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}
