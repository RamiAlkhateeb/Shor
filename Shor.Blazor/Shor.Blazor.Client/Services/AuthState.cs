using Microsoft.JSInterop;
using Shor.Blazor.Client.Models;

namespace Shor.Blazor.Client.Services;

public class AuthState(IJSRuntime js)
{
    private const string StorageKey = "globalconnect.auth";
    public AuthResponseDto? Current { get; private set; }
    public bool IsAuthenticated => Current is not null && !string.IsNullOrWhiteSpace(Current.Token);
    public bool IsPatient => Current?.Role == "Patient";
    public bool IsProvider => Current?.Role == "Provider";
    public bool IsAdmin => Current?.Role == "Admin";

    public async Task InitializeAsync()
    {
        if (Current is not null) return;
        Current = await js.InvokeAsync<string?>("sessionStorage.getItem", StorageKey) is { } raw
            ? System.Text.Json.JsonSerializer.Deserialize<AuthResponseDto>(raw)
            : null;
    }

    public async Task SignInAsync(AuthResponseDto response)
    {
        Current = response;
        await js.InvokeVoidAsync("sessionStorage.setItem", StorageKey, System.Text.Json.JsonSerializer.Serialize(response));
    }

    public async Task SignOutAsync()
    {
        Current = null;
        await js.InvokeVoidAsync("sessionStorage.removeItem", StorageKey);
    }
}
