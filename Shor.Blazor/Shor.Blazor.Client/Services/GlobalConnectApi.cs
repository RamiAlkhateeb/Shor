using System.Net.Http.Headers;
using System.Net.Http.Json;
using Shor.Blazor.Client.Models;

namespace Shor.Blazor.Client.Services;

public class GlobalConnectApi(HttpClient http, AuthState auth)
{
    public Task<List<ProviderSummaryDto>> GetProvidersAsync(string? search = null) =>
        GetAsync<List<ProviderSummaryDto>>(string.IsNullOrWhiteSpace(search) ? "api/public/providers" : $"api/public/providers?search={Uri.EscapeDataString(search)}");

    public Task<ProviderProfileDto> GetProviderAsync(int id) => GetAsync<ProviderProfileDto>($"api/public/provider/{id}");
    public Task<ProviderProfileDto> GetMyProviderAsync() => GetAsync<ProviderProfileDto>("api/providers", true);
    public Task<List<AvailabilitySlotDto>> GetProviderAvailabilityAsync(int id) => GetAsync<List<AvailabilitySlotDto>>($"api/public/provider/{id}/availability");
    public Task<List<AvailabilitySlotDto>> GetMyAvailabilityAsync() => GetAsync<List<AvailabilitySlotDto>>("api/availability", true);
    public Task<List<AppointmentSummaryDto>> GetPatientAppointmentsAsync() => GetAsync<List<AppointmentSummaryDto>>("api/appointments/mine", true);
    public Task<List<AppointmentSummaryDto>> GetDoctorAppointmentsAsync() => GetAsync<List<AppointmentSummaryDto>>("api/appointments/doctor", true);
    public Task<CalendarConnectionStatusDto> GetCalendarStatusAsync() => GetAsync<CalendarConnectionStatusDto>("api/calendar/connection", true);
    public Task<List<ProviderAdminDto>> GetProvidersForAdminAsync() => GetAsync<List<ProviderAdminDto>>("api/admin/providers", true);

    public Task<AuthResponseDto> LoginAsync(LoginRequestDto dto) => PostAsync<LoginRequestDto, AuthResponseDto>("api/auth/login", dto);
    public Task RegisterAsync(RegisterRequestDto dto) => PostAsync<RegisterRequestDto, object>("api/auth/register", dto);
    public Task<AppointmentSummaryDto> CreateAppointmentAsync(int slotId) => PostAsync<object, AppointmentSummaryDto>("api/appointments", new { availabilitySlotId = slotId }, true);
    public Task SubmitPaymentAsync(int id) => PostAsync<object, object>($"api/appointments/{id}/payment-submitted", new { }, true);
    public Task DecideAsync(int id, bool confirm) => PostAsync<object, object>($"api/appointments/{id}/decision", new { confirmPayment = confirm }, true);
    public Task RetryCalendarAsync(int id) => PostAsync<object, object>($"api/appointments/{id}/retry-calendar", new { }, true);
    public Task CreateAvailabilityAsync(DateTime startUtc, DateTime endUtc) => PostAsync<object, object>("api/availability", new { startUtc, endUtc }, true);
    public Task UpdatePaymentInstructionsAsync(string instructions) => SendAsync(HttpMethod.Put, "api/providers/payment-instructions", instructions, true);
    public Task ToggleProviderAsync(int id) => PostAsync<object, object>($"api/admin/toggle-status/{id}", new { }, true);
    public Task<string> GetCalendarAuthorizationUrlAsync() => PostAsync<object, string>("api/calendar/connect", new { }, true);

    public Task CancelAsync(int id) => SendAsync(HttpMethod.Delete, $"api/appointments/{id}", null, true);
    public Task DeleteAvailabilityAsync(int id) => SendAsync(HttpMethod.Delete, $"api/availability/{id}", null, true);

    private async Task<T> GetAsync<T>(string path, bool requiresAuth = false)
    {
        using var request = CreateRequest(HttpMethod.Get, path, requiresAuth);
        using var response = await http.SendAsync(request);
        return await ReadAsync<T>(response);
    }

    private async Task<T> PostAsync<TRequest, T>(string path, TRequest body, bool requiresAuth = false)
    {
        using var request = CreateRequest(HttpMethod.Post, path, requiresAuth);
        request.Content = JsonContent.Create(body);
        using var response = await http.SendAsync(request);
        if (response.StatusCode == System.Net.HttpStatusCode.NoContent) return default!;
        return await ReadAsync<T>(response);
    }

    private async Task SendAsync(HttpMethod method, string path, object? body, bool requiresAuth)
    {
        using var request = CreateRequest(method, path, requiresAuth);
        if (body is not null) request.Content = JsonContent.Create(body);
        using var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode) await ThrowApiError(response);
    }

    private HttpRequestMessage CreateRequest(HttpMethod method, string path, bool requiresAuth)
    {
        var request = new HttpRequestMessage(method, path);
        if (requiresAuth && !string.IsNullOrEmpty(auth.Current?.Token)) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", auth.Current.Token);
        return request;
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        if (!response.IsSuccessStatusCode) await ThrowApiError(response);
        return await response.Content.ReadFromJsonAsync<T>() ?? throw new InvalidOperationException("The server returned an empty response.");
    }

    private static async Task ThrowApiError(HttpResponseMessage response)
    {
        var message = await response.Content.ReadAsStringAsync();
        throw new InvalidOperationException(string.IsNullOrWhiteSpace(message) ? $"Request failed ({(int)response.StatusCode})." : message);
    }
}
