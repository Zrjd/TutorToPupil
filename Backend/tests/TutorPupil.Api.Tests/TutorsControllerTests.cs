using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace TutorPupil.Api.Tests;

public class TutorsControllerTests : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client;

    public TutorsControllerTests(ApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Get_tutors_without_token_returns_401()
    {
        var response = await _client.GetAsync("/api/tutors");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Get_tutors_with_tutor_role_returns_200()
    {
        AuthorizeAsTutor();

        var response = await _client.GetAsync("/api/tutors");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Create_tutor_with_invalid_body_returns_400()
    {
        AuthorizeAsTutor();

        var response = await _client.PostAsJsonAsync("/api/tutors",
            new { name = "", subject = "", hourlyRate = 0 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_tutor_returns_201_and_can_be_read_back()
    {
        AuthorizeAsTutor();

        var createResponse = await _client.PostAsJsonAsync("/api/tutors",
            new { name = "Anna", subject = "Math", hourlyRate = 25 });
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var created = await createResponse.Content.ReadFromJsonAsync<JsonElement>();
        var id = created.GetProperty("id").GetInt32();

        var getResponse = await _client.GetAsync($"/api/tutors/{id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
    }

    [Fact]
    public async Task Get_unknown_tutor_returns_404()
    {
        AuthorizeAsTutor();

        var response = await _client.GetAsync("/api/tutors/999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private void AuthorizeAsTutor()
    {
        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", TestJwt.Create("Tutor"));
    }
}
