using System.Threading.Tasks;
using Microsoft.Maui.Storage;
using TutorPupil.Client.Services;

namespace TutorPupil.Maui.Services;

/// <summary>MAUI-реализация AuthService с хранением токена в SecureStorage.</summary>
public class MauiAuthService : AuthService
{
    public MauiAuthService(HttpClient httpClient, string baseUrl) : base(httpClient, baseUrl) { }

    protected override async Task SaveTokenAsync(string token)
    {
        await SecureStorage.SetAsync("tutorpupil_jwt_token", token);
    }

    protected override async Task<string?> LoadTokenAsync()
    {
        return await SecureStorage.GetAsync("tutorpupil_jwt_token");
    }

    protected override async Task RemoveTokenAsync()
    {
        await Task.Run(() => SecureStorage.Remove("tutorpupil_jwt_token"));
    }
}