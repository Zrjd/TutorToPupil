using System.Text.Json;
using TutorPupil.Client.Contracts;

namespace TutorPupil.Client.Services;

/// <summary>Сервис авторизации: регистрация, вход, хранение токена.</summary>
public class AuthService : ApiClient
{
    private const string TokenKey = "tutorpupil_jwt_token";

    public AuthService(HttpClient httpClient, string baseUrl) : base(httpClient, baseUrl) { }

    /// <summary>Зарегистрировать нового пользователя.</summary>
    public async Task<ServiceResult<RegisterResponse>> RegisterAsync(
        RegisterRequest request, CancellationToken ct = default)
    {
        var result = await PostAsync<RegisterResponse>("api/auth/register", request, ct);
        return result;
    }

    /// <summary>Войти в систему и сохранить JWT-токен.</summary>
    public async Task<ServiceResult<LoginResponse>> LoginAsync(
        LoginRequest request, CancellationToken ct = default)
    {
        var result = await PostAsync<LoginResponse>("api/auth/login", request, ct);
        if (result.IsSuccess && result.Value is not null)
        {
            SetToken(result.Value.Token);
            SaveToken(result.Value.Token);
        }
        return result;
    }

    /// <summary>Выйти из системы и удалить токен.</summary>
    public void Logout()
    {
        ClearToken();
        RemoveToken();
    }

    /// <summary>Получить сохранённый токен (из защищённого хранилища платформы).</summary>
    public string? GetStoredToken() => LoadToken();

    /// <summary>Установить токен извне (например, после восстановления из SecureStorage).</summary>
    public void SetStoredToken(string? token)
    {
        SetToken(token);
        if (token is null)
            RemoveToken();
        else
            SaveToken(token);
    }

    protected virtual void SaveToken(string token) { }
    protected virtual string? LoadToken() => null;
    protected virtual void RemoveToken() { }
}