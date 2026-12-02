using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace TutorPupil.Api.Tests;

public class ConversationsControllerTests : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client;

    public ConversationsControllerTests(ApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Get_without_token_returns_401()
    {
        var response = await _client.GetAsync("/api/conversations");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Get_with_unknown_role_returns_403()
    {
        Authorize("Admin");

        var response = await _client.GetAsync("/api/conversations");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Get_without_linked_profile_returns_403()
    {
        Authorize("Tutor");

        var response = await _client.GetAsync("/api/conversations");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Get_detail_of_missing_conversation_returns_404()
    {
        Authorize("Pupil");

        var response = await _client.GetAsync("/api/conversations/1");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Create_direct_without_linked_tutor_returns_403()
    {
        Authorize("Tutor");

        var response = await _client.PostAsJsonAsync("/api/conversations/direct", new { pupilId = 2 });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Create_direct_with_pupil_role_returns_403()
    {
        Authorize("Pupil");

        var response = await _client.PostAsJsonAsync("/api/conversations/direct", new { pupilId = 2 });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Create_direct_with_zero_pupil_id_returns_400()
    {
        Authorize("Tutor");

        var response = await _client.PostAsJsonAsync("/api/conversations/direct", new { pupilId = 0 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_group_without_linked_tutor_returns_403()
    {
        Authorize("Tutor");

        var response = await _client.PostAsJsonAsync("/api/conversations/group", new { groupId = 1 });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Create_group_with_pupil_role_returns_403()
    {
        Authorize("Pupil");

        var response = await _client.PostAsJsonAsync("/api/conversations/group", new { groupId = 1 });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Get_messages_of_missing_conversation_returns_404()
    {
        Authorize("Pupil");

        var response = await _client.GetAsync("/api/conversations/1/messages?limit=20");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Send_message_to_missing_conversation_returns_404()
    {
        Authorize("Tutor");

        var response = await _client.PostAsJsonAsync(
            "/api/conversations/1/messages",
            new { body = "Hello" });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Send_message_with_empty_body_returns_400()
    {
        Authorize("Tutor");

        var response = await _client.PostAsJsonAsync(
            "/api/conversations/1/messages",
            new { body = "" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private void Authorize(string role)
    {
        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", TestJwt.Create(role, userId: 1));
    }
}
