using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace TutorPupil.Api.Tests;

public class LegacyControllersAuthorizationTests : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client;

    public LegacyControllersAuthorizationTests(ApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Theory]
    [InlineData("/api/lesson")]
    [InlineData("/api/pupil")]
    public async Task Get_without_token_returns_401(string path)
    {
        var response = await _client.GetAsync(path);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/lesson")]
    [InlineData("/api/pupil")]
    public async Task Get_with_pupil_role_returns_403(string path)
    {
        Authorize("Pupil");

        var response = await _client.GetAsync(path);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/lesson")]
    [InlineData("/api/pupil")]
    public async Task Get_with_tutor_role_returns_200(string path)
    {
        Authorize("Tutor");

        var response = await _client.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Create_lesson_with_pupil_role_returns_403()
    {
        Authorize("Pupil");

        var response = await _client.PostAsJsonAsync("/api/lesson", new
        {
            tutorId = 1,
            pupilId = 2,
            scheduledAt = DateTime.UtcNow.AddDays(1),
            durationMinutes = 60
        });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private void Authorize(string role)
    {
        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", TestJwt.Create(role, userId: 1));
    }
}
