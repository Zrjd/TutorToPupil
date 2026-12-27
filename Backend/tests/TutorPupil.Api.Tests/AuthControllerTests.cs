using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TutorPupil.Infrastructure.Data;

namespace TutorPupil.Api.Tests;

public class AuthControllerTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    public AuthControllerTests(ApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Register_then_login_returns_token()
    {
        var registerResponse = await _client.PostAsJsonAsync("/api/auth/register", new
        {
            email = "new-user@example.com",
            password = "Secret1",
            fullName = "New User",
            role = "Tutor"
        });

        Assert.Equal(HttpStatusCode.OK, registerResponse.StatusCode);

        var loginResponse = await _client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "new-user@example.com",
            password = "Secret1"
        });

        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

        var payload = await loginResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(string.IsNullOrWhiteSpace(payload.GetProperty("token").GetString()));
    }

    [Fact]
    public async Task Token_from_login_is_accepted_by_protected_endpoint()
    {
        await _client.PostAsJsonAsync("/api/auth/register", new
        {
            email = "roundtrip@example.com",
            password = "Secret1",
            fullName = "Round Trip",
            role = "Tutor"
        });

        var loginResponse = await _client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "roundtrip@example.com",
            password = "Secret1"
        });
        var payload = await loginResponse.Content.ReadFromJsonAsync<JsonElement>();
        var token = payload.GetProperty("token").GetString();

        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        var response = await _client.GetAsync("/api/tutors");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Register_with_unknown_role_returns_400()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/register", new
        {
            email = "admin-wannabe@example.com",
            password = "Secret1",
            fullName = "Admin Wannabe",
            role = "Admin"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains("role", payload.GetProperty("errors").ToString(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Register_with_duplicate_email_returns_field_error()
    {
        var body = new
        {
            email = "duplicate@example.com",
            password = "Secret1",
            fullName = "Dup One",
            role = "Tutor"
        };

        var first = await _client.PostAsJsonAsync("/api/auth/register", body);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);

        var second = await _client.PostAsJsonAsync("/api/auth/register", body);
        Assert.Equal(HttpStatusCode.BadRequest, second.StatusCode);

        var payload = await second.Content.ReadFromJsonAsync<JsonElement>();
        var errors = payload.GetProperty("errors");
        Assert.True(errors.TryGetProperty("email", out var emailErrors));
        Assert.Contains("email", emailErrors[0].GetString()!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Register_with_short_password_returns_field_error()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/register", new
        {
            email = "short-pass@example.com",
            password = "123",
            fullName = "Short Pass",
            role = "Tutor"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        var errors = payload.GetProperty("errors");
        Assert.True(TryGetError(errors, "password", out var passwordErrors));
        Assert.Contains("6", passwordErrors[0].GetString()!);
    }

    [Fact]
    public async Task Register_with_invalid_email_returns_field_error()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/register", new
        {
            email = "not-an-email",
            password = "Secret1",
            fullName = "Bad Email",
            role = "Tutor"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        var errors = payload.GetProperty("errors");
        Assert.True(TryGetError(errors, "email", out _));
    }

    private static bool TryGetError(JsonElement errors, string key, out JsonElement value)
    {
        foreach (var prop in errors.EnumerateObject())
        {
            if (string.Equals(prop.Name, key, StringComparison.OrdinalIgnoreCase))
            {
                value = prop.Value;
                return true;
            }
        }

        value = default;
        return false;
    }

    [Fact]
    public async Task Login_with_wrong_password_returns_400_with_form_error()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "missing@example.com",
            password = "wrong-password"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        var errors = payload.GetProperty("errors");
        Assert.True(errors.TryGetProperty("form", out var formErrors));
        Assert.Contains("Invalid email or password", formErrors[0].GetString()!);
    }

    [Fact]
    public async Task Login_error_is_russian_when_accept_language_is_russian()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new
            {
                email = "missing-ru@example.com",
                password = "wrong-password"
            })
        };
        request.Headers.AcceptLanguage.ParseAdd("ru-RU,ru;q=0.9,en;q=0.5");

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        var formErrors = payload.GetProperty("errors").GetProperty("form");
        Assert.Contains("Неверный", formErrors[0].GetString()!);
    }

    [Fact]
    public async Task Register_success_message_follows_accept_language()
    {
        var english = await PostJsonWithLanguageAsync("/api/auth/register", new
        {
            email = "localized-register-en@example.com",
            password = "Secret1",
            fullName = "Localized English",
            role = "Tutor"
        }, "en");
        var englishPayload = await english.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("User registered successfully.", englishPayload.GetProperty("message").GetString());

        var russian = await PostJsonWithLanguageAsync("/api/auth/register", new
        {
            email = "localized-register-ru@example.com",
            password = "Secret1",
            fullName = "Localized Russian",
            role = "Tutor"
        }, "ru");
        var russianPayload = await russian.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Пользователь успешно зарегистрирован", russianPayload.GetProperty("message").GetString());
    }

    [Fact]
    public async Task Register_persists_supported_language_from_accept_language()
    {
        var email = "language-persist@example.com";
        await PostJsonWithLanguageAsync("/api/auth/register", new
        {
            email,
            password = "Secret1",
            fullName = "Language Persist",
            role = "Pupil"
        }, "ru-RU");

        var token = await LoginAsync(email);
        var me = await GetMeAsync(token);

        Assert.Equal("ru", me.GetProperty("preferredUiLanguage").GetString());
    }

    [Fact]
    public async Task Register_uses_english_for_unsupported_or_missing_language()
    {
        var unsupportedEmail = "language-unsupported@example.com";
        var unsupported = await PostJsonWithLanguageAsync("/api/auth/register", new
        {
            email = unsupportedEmail,
            password = "Secret1",
            fullName = "Unsupported Language",
            role = "Tutor"
        }, "de-DE");
        Assert.Equal(HttpStatusCode.OK, unsupported.StatusCode);

        var missing = await _client.PostAsJsonAsync("/api/auth/register", new
        {
            email = "language-missing@example.com",
            password = "Secret1",
            fullName = "Missing Language",
            role = "Tutor"
        });
        Assert.Equal(HttpStatusCode.OK, missing.StatusCode);

        var unsupportedMe = await GetMeAsync(await LoginAsync(unsupportedEmail));
        var missingMe = await GetMeAsync(await LoginAsync("language-missing@example.com"));

        Assert.Equal("en", unsupportedMe.GetProperty("preferredUiLanguage").GetString());
        Assert.Equal("en", missingMe.GetProperty("preferredUiLanguage").GetString());
    }

    [Fact]
    public async Task Login_backfills_missing_language_from_accept_language()
    {
        var email = "language-backfill@example.com";
        await PostJsonWithLanguageAsync("/api/auth/register", new
        {
            email,
            password = "Secret1",
            fullName = "Language Backfill",
            role = "Tutor"
        }, "en");

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var user = await db.Users.SingleAsync(u => u.Email == email);
            user.PreferredUiLanguage = null;
            await db.SaveChangesAsync();
        }

        using var loginRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new { email, password = "Secret1" })
        };
        loginRequest.Headers.AcceptLanguage.ParseAdd("ru");
        var loginResponse = await _client.SendAsync(loginRequest);
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        var loginPayload = await loginResponse.Content.ReadFromJsonAsync<JsonElement>();
        var token = loginPayload.GetProperty("token").GetString();

        var me = await GetMeAsync(token);
        Assert.Equal("ru", me.GetProperty("preferredUiLanguage").GetString());
    }

    [Fact]
    public async Task Update_language_endpoint_persists_and_returns_profile()
    {
        var email = "language-update@example.com";
        await PostJsonWithLanguageAsync("/api/auth/register", new
        {
            email,
            password = "Secret1",
            fullName = "Language Update",
            role = "Tutor"
        }, "en");
        var token = await LoginAsync(email);
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var request = new HttpRequestMessage(HttpMethod.Put, "/api/auth/me/language")
        {
            Content = JsonContent.Create(new { language = "ru" })
        };
        request.Headers.AcceptLanguage.ParseAdd("en");
        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("ru", payload.GetProperty("preferredUiLanguage").GetString());

        var me = await _client.GetFromJsonAsync<JsonElement>("/api/auth/me");
        Assert.Equal("ru", me.GetProperty("preferredUiLanguage").GetString());
    }

    [Fact]
    public async Task Update_language_rejects_unsupported_language_in_request_language()
    {
        var email = "language-invalid@example.com";
        await PostJsonWithLanguageAsync("/api/auth/register", new
        {
            email,
            password = "Secret1",
            fullName = "Language Invalid",
            role = "Tutor"
        }, "en");
        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", await LoginAsync(email));
        _client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("en");

        var response = await _client.PutAsJsonAsync("/api/auth/me/language", new { language = "de" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        var errors = payload.GetProperty("errors");
        Assert.True(TryGetError(errors, "language", out var languageErrors), errors.ToString());
        Assert.Contains("interface language is not supported",
            languageErrors[0].GetString()!,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Update_language_requires_authentication()
    {
        var response = await _client.PutAsJsonAsync("/api/auth/me/language", new { language = "ru" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private async Task<HttpResponseMessage> PostJsonWithLanguageAsync(string path, object body, string language)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, path)
        {
            Content = JsonContent.Create(body)
        };
        request.Headers.AcceptLanguage.ParseAdd(language);
        return await _client.SendAsync(request);
    }

    private async Task<string> LoginAsync(string email)
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login", new
        {
            email,
            password = "Secret1"
        });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        return payload.GetProperty("token").GetString()!;
    }

    private async Task<JsonElement> GetMeAsync(string token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }
}
