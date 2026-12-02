using Microsoft.Maui.Storage;
using TutorPupil.Client.Services;

namespace TutorPupil.Maui.Services;

/// <summary>MAUI-реализация AuthService с хранением токена в SecureStorage.</summary>
public class MauiAuthService : AuthService
{
    public MauiAuthService(HttpClient httpClient, string baseUrl) : base(httpClient, baseUrl) { }

    protected override void SaveToken(string token)
    {
        SecureStorage.SetAsync("tutorpupil_jwt_token", token).Wait();
    }

    protected override string? LoadToken()
    {
        return SecureStorage.GetAsync("tutorpupil_jwt_token").Result;
    }

    protected override void RemoveToken()
    {
        SecureStorage.Remove("tutorpupil_jwt_token");
    }
}