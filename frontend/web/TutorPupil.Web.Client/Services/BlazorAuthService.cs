using Microsoft.AspNetCore.Components.WebAssembly.Authentication;
using Microsoft.JSInterop;
using TutorPupil.Client.Services;

namespace TutorPupil.Web.Client.Services;

/// <summary>Blazor WASM-реализация AuthService с хранением токена в localStorage.</summary>
public class BlazorAuthService : AuthService
{
    private const string TokenKey = "tutorpupil_jwt_token";

    private readonly IJSRuntime _js;

    public BlazorAuthService(HttpClient httpClient, string baseUrl, IJSRuntime js)
        : base(httpClient, baseUrl)
    {
        _js = js;
    }

    /// <summary>Восстановить токен из localStorage в HTTP-заголовок при старте приложения.</summary>
    public async Task InitializeAsync()
    {
        try
        {
            var token = await _js.InvokeAsync<string?>("localStorage.getItem", TokenKey);
            if (!string.IsNullOrWhiteSpace(token))
                SetToken(token);
        }
        catch (JSException)
        {
            // localStorage недоступен (например, приватный режим) — работаем без токена.
        }
    }

    protected override Task SaveTokenAsync(string token) =>
        _js.InvokeVoidAsync("localStorage.setItem", TokenKey, token).AsTask();

    protected override async Task<string?> LoadTokenAsync()
    {
        try
        {
            return await _js.InvokeAsync<string?>("localStorage.getItem", TokenKey);
        }
        catch (JSException)
        {
            return null;
        }
    }

    protected override Task RemoveTokenAsync() =>
        _js.InvokeVoidAsync("localStorage.removeItem", TokenKey).AsTask();
}
