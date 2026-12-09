using Google.Apis.Auth.OAuth2;
using Google.Apis.Auth.OAuth2.Flows;
using Google.Apis.Auth.OAuth2.Responses;
using Google.Apis.Calendar.v3;
using Google.Apis.Calendar.v3.Data;
using Google.Apis.Services;
using GlobalConnect.Application.Modules.Appointments.DTOs;
using GlobalConnect.Application.Modules.Appointments.Interfaces;
using GlobalConnect.Infrastructure.Data;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace GlobalConnect.Infrastructure.Services;

public class GoogleCalendarService(
    GlobalConnectDbContext context,
    IConfiguration configuration,
    IDataProtectionProvider dataProtectionProvider) : IGoogleCalendarService
{
    private static readonly string CalendarScope = CalendarService.Scope.CalendarEvents;
    private readonly IDataProtector _tokenProtector = dataProtectionProvider.CreateProtector("GlobalConnect.Calendar.RefreshToken.v1");
    private readonly ITimeLimitedDataProtector _stateProtector = dataProtectionProvider
        .CreateProtector("GlobalConnect.Calendar.OAuthState.v1").ToTimeLimitedDataProtector();

    public string GetAuthorizationUrl(int providerId)
    {
        var redirectUri = GetRedirectUri();
        var flow = CreateFlow();
        var request = flow.CreateAuthorizationCodeRequest(redirectUri);
        request.Scope = CalendarScope;
        request.State = _stateProtector.Protect(providerId.ToString(), TimeSpan.FromMinutes(10));
        return $"{request.Build()}&access_type=offline&prompt=consent";
    }

    public async Task HandleAuthorizationCallbackAsync(string state, string code, CancellationToken cancellationToken = default)
    {
        var providerIdText = _stateProtector.Unprotect(state, out _);
        if (!int.TryParse(providerIdText, out var providerId)) throw new InvalidOperationException("Invalid Google authorization state.");
        var providerExists = await context.Users.AnyAsync(u => u.Id == providerId && u.Role == GlobalConnect.Domain.Models.UserRoles.Provider, cancellationToken);
        if (!providerExists) throw new KeyNotFoundException("Provider not found.");

        var token = await CreateFlow().ExchangeCodeForTokenAsync(providerId.ToString(), code, GetRedirectUri(), cancellationToken);
        if (string.IsNullOrWhiteSpace(token.RefreshToken))
            throw new InvalidOperationException("Google did not return a refresh token. Disconnect the app in Google and try again.");

        var connection = await context.ProviderCalendarConnections.SingleOrDefaultAsync(c => c.ProviderId == providerId, cancellationToken);
        if (connection is null)
        {
            connection = new Domain.Models.ProviderCalendarConnection { ProviderId = providerId };
            context.ProviderCalendarConnections.Add(connection);
        }
        connection.EncryptedRefreshToken = _tokenProtector.Protect(token.RefreshToken);
        connection.ConnectedUtc = DateTime.UtcNow;
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<CalendarConnectionStatusDto> GetConnectionStatusAsync(int providerId)
    {
        var connection = await context.ProviderCalendarConnections.AsNoTracking()
            .SingleOrDefaultAsync(c => c.ProviderId == providerId);
        return new CalendarConnectionStatusDto
        {
            IsConnected = connection is not null,
            CalendarId = connection?.CalendarId ?? "primary"
        };
    }

    public async Task<(string EventId, string MeetUrl)> CreateMeetingAsync(int appointmentId, CancellationToken cancellationToken = default)
    {
        var appointment = await context.Appointments
            .Include(a => a.Provider).Include(a => a.Patient)
            .SingleOrDefaultAsync(a => a.Id == appointmentId, cancellationToken)
            ?? throw new KeyNotFoundException("Appointment not found.");
        if (!string.IsNullOrWhiteSpace(appointment.GoogleCalendarEventId) && !string.IsNullOrWhiteSpace(appointment.GoogleMeetUrl))
            return (appointment.GoogleCalendarEventId, appointment.GoogleMeetUrl);

        var connection = await context.ProviderCalendarConnections.SingleOrDefaultAsync(c => c.ProviderId == appointment.ProviderId, cancellationToken)
            ?? throw new InvalidOperationException("Connect your Google Calendar before confirming payments.");
        var refreshToken = _tokenProtector.Unprotect(connection.EncryptedRefreshToken);
        var credential = new UserCredential(CreateFlow(), appointment.ProviderId.ToString(), new TokenResponse { RefreshToken = refreshToken });
        if (!await credential.RefreshTokenAsync(cancellationToken))
            throw new InvalidOperationException("Google Calendar authorization has expired. Reconnect your calendar.");

        using var calendar = new CalendarService(new BaseClientService.Initializer
        {
            HttpClientInitializer = credential,
            ApplicationName = "GlobalConnect"
        });
        var calendarEvent = new Event
        {
            Summary = $"GlobalConnect appointment with {appointment.Patient.Name}",
            Description = "Confirmed through GlobalConnect.",
            Start = new EventDateTime { DateTimeDateTimeOffset = appointment.StartUtc },
            End = new EventDateTime { DateTimeDateTimeOffset = appointment.EndUtc },
            Attendees = new List<EventAttendee>
            {
                new() { Email = appointment.Provider.Email },
                new() { Email = appointment.Patient.Email }
            },
            ConferenceData = new ConferenceData
            {
                CreateRequest = new CreateConferenceRequest { RequestId = $"globalconnect-{appointment.Id}" }
            }
        };
        var insert = calendar.Events.Insert(calendarEvent, connection.CalendarId);
        insert.ConferenceDataVersion = 1;
        insert.SendUpdates = EventsResource.InsertRequest.SendUpdatesEnum.All;
        var created = await insert.ExecuteAsync(cancellationToken);
        var meetUrl = created.HangoutLink ?? created.ConferenceData?.EntryPoints?.FirstOrDefault(p => p.EntryPointType == "video")?.Uri;
        if (string.IsNullOrWhiteSpace(meetUrl)) throw new InvalidOperationException("Google Calendar did not return a Meet link.");
        return (created.Id, meetUrl);
    }

    private GoogleAuthorizationCodeFlow CreateFlow()
    {
        var clientId = configuration["GoogleCalendar:ClientId"];
        var clientSecret = configuration["GoogleCalendar:ClientSecret"];
        if (string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(clientSecret))
            throw new InvalidOperationException("Google Calendar credentials are not configured.");
        return new GoogleAuthorizationCodeFlow(new GoogleAuthorizationCodeFlow.Initializer
        {
            ClientSecrets = new ClientSecrets { ClientId = clientId, ClientSecret = clientSecret },
            Scopes = new[] { CalendarScope }
        });
    }

    private string GetRedirectUri() => configuration["GoogleCalendar:RedirectUri"]
        ?? throw new InvalidOperationException("GoogleCalendar:RedirectUri is not configured.");
}
