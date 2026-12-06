using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace TutorPupil.Api.Tests;

public class AuthControllerTests : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client;

    public AuthControllerTests(ApiFactory factory)
    {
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
        Assert.Contains("Неверный", formErrors[0].GetString()!);
    }
}
