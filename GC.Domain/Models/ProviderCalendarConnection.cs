namespace GlobalConnect.Domain.Models;

public class ProviderCalendarConnection
{
    public int Id { get; set; }
    public int ProviderId { get; set; }
    public User Provider { get; set; } = null!;
    public string CalendarId { get; set; } = "primary";
    public string EncryptedRefreshToken { get; set; } = string.Empty;
    public DateTime ConnectedUtc { get; set; } = DateTime.UtcNow;
}
