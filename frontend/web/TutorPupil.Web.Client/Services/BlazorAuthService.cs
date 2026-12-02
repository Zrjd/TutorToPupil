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

    protected override void SaveToken(string token) =>
        _ = _js.InvokeVoidAsync("localStorage.setItem", TokenKey, token).AsTask();

    protected override string? LoadToken() => null; // токен читается асинхронно в InitializeAsync

    protected override void RemoveToken() =>
        _ = _js.InvokeVoidAsync("localStorage.removeItem", TokenKey).AsTask();
}
