using System.Text.Json;
using TutorPupil.Client.Contracts;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Contracts.Requests;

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
            await SaveTokenAsync(result.Value.Token);
        }
        return result;
    }

    /// <summary>Текущий пользователь и связанные профили.</summary>
    public Task<ServiceResult<CurrentUserDto>> GetMeAsync(CancellationToken ct = default) =>
        GetAsync<CurrentUserDto>("api/auth/me", ct);

    /// <summary>Сохранить язык интерфейса в профиле пользователя.</summary>
    public Task<ServiceResult<CurrentUserDto>> UpdateLanguageAsync(
        string language, CancellationToken ct = default) =>
        PutAsync<CurrentUserDto>("api/auth/me/language",
            new UpdateUiLanguageRequest { Language = language }, ct);

    /// <summary>Запросить письмо восстановления пароля.</summary>
    public Task<ServiceResult<ForgotPasswordResponse>> ForgotPasswordAsync(
        ForgotPasswordRequest request, CancellationToken ct = default) =>
        PostAsync<ForgotPasswordResponse>("api/auth/forgot-password", request, ct);

    /// <summary>Установить новый пароль по токену из письма.</summary>
    public Task<ServiceResult> ResetPasswordAsync(
        ResetPasswordRequest request, CancellationToken ct = default) =>
        PostNoContentAsync("api/auth/reset-password", request, ct);

    /// <summary>Выйти из системы и удалить токен.</summary>
    public void Logout()
    {
        ClearToken();
        _ = RemoveTokenAsync();
    }

    /// <summary>Получить сохранённый токен (из защищённого хранилища платформы).</summary>
    public string? GetStoredToken() => LoadToken();

    /// <summary>Получить сохранённый токен асинхронно.</summary>
    public Task<string?> GetStoredTokenAsync() => LoadTokenAsync();

    /// <summary>Установить токен извне (например, после восстановления из SecureStorage).</summary>
    public void SetStoredToken(string? token)
    {
        SetToken(token);
        if (token is null)
            _ = RemoveTokenAsync();
        else
            _ = SaveTokenAsync(token);
    }

    /// <summary>Установить токен извне асинхронно.</summary>
    public async Task SetStoredTokenAsync(string? token)
    {
        SetToken(token);
        if (token is null)
            await RemoveTokenAsync();
        else
            await SaveTokenAsync(token);
    }

    protected virtual Task SaveTokenAsync(string token) => Task.CompletedTask;
    protected virtual Task<string?> LoadTokenAsync() => Task.FromResult<string?>(null);
    protected virtual Task RemoveTokenAsync() => Task.CompletedTask;

    protected virtual void SaveToken(string token) { }
    protected virtual string? LoadToken() => null;
    protected virtual void RemoveToken() { }
}