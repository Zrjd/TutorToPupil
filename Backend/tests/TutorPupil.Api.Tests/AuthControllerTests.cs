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
    }

    [Fact]
    public async Task Login_with_wrong_password_returns_401()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "missing@example.com",
            password = "wrong-password"
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
