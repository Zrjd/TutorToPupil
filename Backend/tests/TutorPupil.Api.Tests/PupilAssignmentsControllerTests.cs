using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace TutorPupil.Api.Tests;

public class PupilAssignmentsControllerTests : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client;

    public PupilAssignmentsControllerTests(ApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Get_assignments_without_token_returns_401()
    {
        var response = await _client.GetAsync("/api/pupil/assignments");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Get_assignments_with_tutor_role_returns_403()
    {
        Authorize("Tutor");

        var response = await _client.GetAsync("/api/pupil/assignments");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Get_assignments_returns_501_while_stubbed()
    {
        Authorize("Pupil");

        var response = await _client.GetAsync("/api/pupil/assignments");

        Assert.Equal(HttpStatusCode.NotImplemented, response.StatusCode);
    }

    [Fact]
    public async Task Get_assignment_returns_501_while_stubbed()
    {
        Authorize("Pupil");

        var response = await _client.GetAsync("/api/pupil/assignments/1");

        Assert.Equal(HttpStatusCode.NotImplemented, response.StatusCode);
    }

    [Fact]
    public async Task Submit_vocabulary_returns_501_while_stubbed()
    {
        Authorize("Pupil");

        var response = await _client.PostAsJsonAsync("/api/pupil/assignments/1/submissions/vocabulary", new
        {
            answers = new[] { new { itemId = 1, givenText = "кошка" } }
        });

        Assert.Equal(HttpStatusCode.NotImplemented, response.StatusCode);
    }

    [Fact]
    public async Task Submit_vocabulary_with_empty_answers_returns_400()
    {
        Authorize("Pupil");

        var response = await _client.PostAsJsonAsync("/api/pupil/assignments/1/submissions/vocabulary", new
        {
            answers = Array.Empty<object>()
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Submit_sentence_build_without_words_returns_400()
    {
        Authorize("Pupil");

        var response = await _client.PostAsJsonAsync("/api/pupil/assignments/1/submissions/sentence-build", new
        {
            answers = new[] { new { itemId = 1, selectedWordIds = Array.Empty<int>() } }
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Get_submission_returns_501_while_stubbed()
    {
        Authorize("Pupil");

        var response = await _client.GetAsync("/api/pupil/submissions/1");

        Assert.Equal(HttpStatusCode.NotImplemented, response.StatusCode);
    }

    private void Authorize(string role)
    {
        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", TestJwt.Create(role, userId: 1));
    }
}
