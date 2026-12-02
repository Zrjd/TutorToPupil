using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace TutorPupil.Api.Tests;

public class GroupsControllerTests : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client;

    public GroupsControllerTests(ApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Get_without_token_returns_401()
    {
        var response = await _client.GetAsync("/api/groups");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Get_with_pupil_role_returns_403()
    {
        Authorize("Pupil");

        var response = await _client.GetAsync("/api/groups");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Get_without_linked_tutor_returns_403()
    {
        Authorize("Tutor");

        var response = await _client.GetAsync("/api/groups");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Get_detail_without_linked_tutor_returns_403()
    {
        Authorize("Tutor");

        var response = await _client.GetAsync("/api/groups/1");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Create_without_linked_tutor_returns_403()
    {
        Authorize("Tutor");

        var response = await _client.PostAsJsonAsync("/api/groups", new { name = "Beginners" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Create_with_empty_name_returns_400()
    {
        Authorize("Tutor");

        var response = await _client.PostAsJsonAsync("/api/groups", new { name = "" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Update_without_linked_tutor_returns_403()
    {
        Authorize("Tutor");

        var response = await _client.PutAsJsonAsync("/api/groups/1", new { name = "Advanced" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Archive_without_linked_tutor_returns_403()
    {
        Authorize("Tutor");

        var response = await _client.PostAsync("/api/groups/1/archive", null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Unarchive_without_linked_tutor_returns_403()
    {
        Authorize("Tutor");

        var response = await _client.PostAsync("/api/groups/1/unarchive", null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Add_member_without_linked_tutor_returns_403()
    {
        Authorize("Tutor");

        var response = await _client.PostAsJsonAsync("/api/groups/1/members", new { pupilId = 2 });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Add_member_with_zero_pupil_id_returns_400()
    {
        Authorize("Tutor");

        var response = await _client.PostAsJsonAsync("/api/groups/1/members", new { pupilId = 0 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Remove_member_without_linked_tutor_returns_403()
    {
        Authorize("Tutor");

        var response = await _client.DeleteAsync("/api/groups/1/members/2");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private void Authorize(string role)
    {
        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", TestJwt.Create(role, userId: 1));
    }
}
