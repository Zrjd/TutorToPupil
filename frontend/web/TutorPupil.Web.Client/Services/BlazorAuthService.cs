using Microsoft.AspNetCore.Components.WebAssembly.Authentication;
using TutorPupil.Client.Contracts;
using TutorPupil.Client.Services;
using System.Net.Http.Headers;

namespace TutorPupil.Web.Client.Services;

/// <summary>Blazor WASM-реализация AuthService с хранением токена в localStorage.</summary>
public class BlazorAuthService : AuthService
{
    public BlazorAuthService(HttpClient httpClient, string baseUrl)
        : base(httpClient, baseUrl)
    {
    }

    protected override void SaveToken(string token)
    {
        // In Blazor WASM, token is stored in localStorage via JS interop or AuthenticationStateProvider
        // For MVP, we store it in the base class header and rely on browser session
        var js = new JSRuntimeWrapper();
        js.SetItem("tutorpupil_jwt_token", token);
    }

    protected override string? LoadToken()
    {
        var js = new JSRuntimeWrapper();
        return js.GetItem("tutorpupil_jwt_token");
    }

    protected override void RemoveToken()
    {
        var js = new JSRuntimeWrapper();
        js.RemoveItem("tutorpupil_jwt_token");
    }
}

/// <summary>Обёртка над localStorage через JS interop (заглушка для MVP).</summary>
public class JSRuntimeWrapper
{
    public void SetItem(string key, string value) { /* JS interop will be implemented */ }
    public string? GetItem(string key) => null;
    public void RemoveItem(string key) { }
}