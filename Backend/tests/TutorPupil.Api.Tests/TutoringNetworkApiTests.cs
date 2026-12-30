using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace TutorPupil.Api.Tests;

public class TutoringNetworkApiTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public TutoringNetworkApiTests(ApiFactory factory) => _factory = factory;

    private static async Task<string> RegisterAndLoginAsync(HttpClient client, string email, string role)
    {
        var register = await client.PostAsJsonAsync("/api/auth/register", new
        {
            email,
            password = "Secret1",
            fullName = "Test User",
            role
        });
        Assert.Equal(HttpStatusCode.OK, register.StatusCode);

        var login = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email,
            password = "Secret1"
        });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var payload = await login.Content.ReadFromJsonAsync<JsonElement>();
        return payload.GetProperty("token").GetString()!;
    }

    private static HttpClient Authed(ApiFactory factory, string token)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    [Fact]
    public async Task Registration_creates_linked_profile_and_me_returns_role_ids()
    {
        var client = _factory.CreateClient();
        var tutorToken = await RegisterAndLoginAsync(client, "api-tutor-me@example.com", "Tutor");
        var pupilToken = await RegisterAndLoginAsync(client, "api-pupil-me@example.com", "Pupil");

        var tutor = await Authed(_factory, tutorToken).GetFromJsonAsync<JsonElement>("/api/auth/me");
        Assert.Equal("Tutor", tutor.GetProperty("role").GetString());
        Assert.NotEqual(JsonValueKind.Null, tutor.GetProperty("tutorId").ValueKind);
        Assert.Equal(JsonValueKind.Null, tutor.GetProperty("pupilId").ValueKind);

        var pupil = await Authed(_factory, pupilToken).GetFromJsonAsync<JsonElement>("/api/auth/me");
        Assert.Equal("Pupil", pupil.GetProperty("role").GetString());
        Assert.NotEqual(JsonValueKind.Null, pupil.GetProperty("pupilId").ValueKind);

        var anonymous = await client.PostAsJsonAsync("/api/auth/register", new
        {
            email = "api-admin-register@example.com",
            password = "Secret1",
            fullName = "Admin",
            role = "Admin"
        });
        Assert.Equal(HttpStatusCode.BadRequest, anonymous.StatusCode);
    }

    [Fact]
    public async Task Tutor_profile_and_catalog_flow_through_api()
    {
        var client = _factory.CreateClient();
        var tutorToken = await RegisterAndLoginAsync(client, "api-tutor-profile@example.com", "Tutor");
        var pupilToken = await RegisterAndLoginAsync(client, "api-pupil-catalog@example.com", "Pupil");
        var tutor = Authed(_factory, tutorToken);
        var pupil = Authed(_factory, pupilToken);

        var enableWithoutLevels = await tutor.PutAsJsonAsync("/api/tutor-profile/availability", new { isAvailable = true });
        Assert.Equal(HttpStatusCode.Conflict, enableWithoutLevels.StatusCode);

        var update = await tutor.PutAsJsonAsync("/api/tutor-profile", new
        {
            name = "Anna",
            bio = "English for exams",
            levels = new[] { "B2", "A1" }
        });
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        var profile = await update.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(new[] { "A1", "B2" }, profile.GetProperty("levels").EnumerateArray().Select(e => e.GetString()));

        var enable = await tutor.PutAsJsonAsync("/api/tutor-profile/availability", new { isAvailable = true });
        Assert.Equal(HttpStatusCode.OK, enable.StatusCode);

        var catalog = await pupil.GetFromJsonAsync<JsonElement>("/api/tutor-catalog");
        Assert.Contains(catalog.EnumerateArray(), t => t.GetProperty("name").GetString() == "Anna");

        var disable = await tutor.PutAsJsonAsync("/api/tutor-profile/availability", new { isAvailable = false });
        Assert.Equal(HttpStatusCode.OK, disable.StatusCode);
        var hidden = await pupil.GetFromJsonAsync<JsonElement>("/api/tutor-catalog");
        Assert.DoesNotContain(hidden.EnumerateArray(), t => t.GetProperty("name").GetString() == "Anna");

        var levels = await pupil.GetFromJsonAsync<JsonElement>("/api/levels");
        Assert.Equal(6, levels.GetArrayLength());
    }

    [Fact]
    public async Task Invite_resolves_card_and_request_accept_activates_student()
    {
        var client = _factory.CreateClient();
        var tutorToken = await RegisterAndLoginAsync(client, "api-tutor-invite@example.com", "Tutor");
        var pupilToken = await RegisterAndLoginAsync(client, "api-pupil-invite@example.com", "Pupil");
        var tutor = Authed(_factory, tutorToken);
        var pupil = Authed(_factory, pupilToken);

        await tutor.PutAsJsonAsync("/api/tutor-profile", new
        {
            name = "Boris", bio = "Speaking", levels = new[] { "B1" }
        });
        await tutor.PutAsJsonAsync("/api/tutor-profile/availability", new { isAvailable = true });

        var created = await tutor.PostAsJsonAsync("/api/tutor-invites", new { type = "Shared" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var invite = await created.Content.ReadFromJsonAsync<JsonElement>();
        var token = invite.GetProperty("token").GetString()!;
        var code = invite.GetProperty("code").GetString()!;

        var card = await pupil.GetFromJsonAsync<JsonElement>($"/api/invites/{token}");
        Assert.Equal("Boris", card.GetProperty("name").GetString());
        Assert.Empty((await pupil.GetFromJsonAsync<JsonElement>("/api/pupil/tutors")).EnumerateArray());

        var resolvedCode = await pupil.PostAsJsonAsync("/api/invites/resolve-code", new { code });
        Assert.Equal(HttpStatusCode.OK, resolvedCode.StatusCode);

        var request = await pupil.PostAsJsonAsync("/api/student-requests", new
        {
            tutorId = card.GetProperty("id").GetInt32(),
            goal = "Свободно говорить",
            levelCode = "B1",
            inviteToken = token
        });
        Assert.Equal(HttpStatusCode.Created, request.StatusCode);
        var requestPayload = await request.Content.ReadFromJsonAsync<JsonElement>();
        var requestId = requestPayload.GetProperty("id").GetInt32();
        Assert.True(requestPayload.GetProperty("conversationId").GetInt32() > 0);

        Assert.Empty((await pupil.GetFromJsonAsync<JsonElement>("/api/pupil/tutors")).EnumerateArray());

        var tutorRequests = await tutor.GetFromJsonAsync<JsonElement>("/api/tutor/student-requests");
        Assert.Contains(tutorRequests.EnumerateArray(), r => r.GetProperty("id").GetInt32() == requestId);

        var declined = await tutor.PostAsync($"/api/student-requests/{requestId}/decline", null);
        Assert.Equal(HttpStatusCode.OK, declined.StatusCode);

        var accepted = await tutor.PostAsync($"/api/student-requests/{requestId}/accept", null);
        Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);

        var myTutors = await pupil.GetFromJsonAsync<JsonElement>("/api/pupil/tutors");
        Assert.Contains(myTutors.EnumerateArray(), t => t.GetProperty("name").GetString() == "Boris");
        var students = await tutor.GetFromJsonAsync<JsonElement>("/api/tutor/students");
        Assert.Contains(students.EnumerateArray(), s => s.GetProperty("name").GetString() == "Test User");

        var ended = await pupil.PostAsJsonAsync(
            $"/api/pupil/tutors/{card.GetProperty("id").GetInt32()}/end",
            new { reason = "Переезд" });
        Assert.Equal(HttpStatusCode.NoContent, ended.StatusCode);
        Assert.Empty((await pupil.GetFromJsonAsync<JsonElement>("/api/pupil/tutors")).EnumerateArray());
    }

    [Fact]
    public async Task Admin_journal_is_only_for_admin_role()
    {
        var client = _factory.CreateClient();
        var pupilToken = await RegisterAndLoginAsync(client, "api-journal-pupil@example.com", "Pupil");
        var pupil = Authed(_factory, pupilToken);

        var denied = await pupil.GetAsync("/api/admin/password-reset-requests");
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);

        var admin = Authed(_factory, TestJwt.Create("Admin", 1));
        var allowed = await admin.GetAsync("/api/admin/password-reset-requests");
        Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
        var payload = await allowed.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(JsonValueKind.Array, payload.ValueKind);
    }

    [Fact]
    public async Task Forgot_password_sends_email_resets_once_and_invalidates_old_jwt()
    {
        var client = _factory.CreateClient();
        const string email = "api-reset-flow@example.com";
        var oldToken = await RegisterAndLoginAsync(client, email, "Pupil");
        var oldClient = Authed(_factory, oldToken);

        Assert.Equal(HttpStatusCode.OK, (await oldClient.GetAsync("/api/auth/me")).StatusCode);

        var forgot = await client.PostAsJsonAsync("/api/auth/forgot-password", new { email = email.ToUpperInvariant() });
        Assert.Equal(HttpStatusCode.OK, forgot.StatusCode);
        var forgotPayload = await forgot.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(string.IsNullOrWhiteSpace(forgotPayload.GetProperty("message").GetString()));
        Assert.False(forgotPayload.TryGetProperty("devResetLink", out _));

        var sent = Assert.Single(
            _factory.EmailSender.Sent,
            s => s.Email.Equals(email, StringComparison.OrdinalIgnoreCase));
        var query = ParseQuery(new Uri(sent.Link).Query);
        Assert.Equal(email, query["email"]);
        Assert.False(string.IsNullOrEmpty(query["token"]));

        var reset = await client.PostAsJsonAsync("/api/auth/reset-password", new
        {
            email = query["email"],
            token = query["token"],
            newPassword = "NewSecret1"
        });
        Assert.Equal(HttpStatusCode.NoContent, reset.StatusCode);

        var staleToken = await oldClient.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, staleToken.StatusCode);

        var reused = await client.PostAsJsonAsync("/api/auth/reset-password", new
        {
            email = query["email"],
            token = query["token"],
            newPassword = "AnotherSecret1"
        });
        Assert.Equal(HttpStatusCode.BadRequest, reused.StatusCode);

        var oldLogin = await client.PostAsJsonAsync("/api/auth/login", new { email, password = "Secret1" });
        Assert.Equal(HttpStatusCode.BadRequest, oldLogin.StatusCode);
        var newLogin = await client.PostAsJsonAsync("/api/auth/login", new { email, password = "NewSecret1" });
        Assert.Equal(HttpStatusCode.OK, newLogin.StatusCode);

        var admin = Authed(_factory, TestJwt.Create("Admin", 1));
        var journal = await admin.GetFromJsonAsync<JsonElement>("/api/admin/password-reset-requests?page=1&pageSize=200");
        var entry = journal.EnumerateArray()
            .First(e => e.GetProperty("email").GetString() == email);
        Assert.Equal("Sent", entry.GetProperty("deliveryStatus").GetString());
        Assert.NotEqual(JsonValueKind.Null, entry.GetProperty("completedAt").ValueKind);
        Assert.DoesNotContain("token", journal.ToString(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Forgot_password_unknown_email_matches_generic_response()
    {
        var client = _factory.CreateClient();
        const string existing = "api-generic-existing@example.com";
        await RegisterAndLoginAsync(client, existing, "Tutor");

        var known = await client.PostAsJsonAsync("/api/auth/forgot-password", new { email = existing });
        var unknown = await client.PostAsJsonAsync("/api/auth/forgot-password", new { email = "api-generic-missing@example.com" });

        Assert.Equal(HttpStatusCode.OK, known.StatusCode);
        Assert.Equal(HttpStatusCode.OK, unknown.StatusCode);
        var knownPayload = await known.Content.ReadFromJsonAsync<JsonElement>();
        var unknownPayload = await unknown.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(
            knownPayload.GetProperty("message").GetString(),
            unknownPayload.GetProperty("message").GetString());
        Assert.False(knownPayload.TryGetProperty("devResetLink", out _));
        Assert.False(unknownPayload.TryGetProperty("devResetLink", out _));

        var admin = Authed(_factory, TestJwt.Create("Admin", 1));
        var journal = await admin.GetFromJsonAsync<JsonElement>("/api/admin/password-reset-requests?page=1&pageSize=200");
        Assert.Contains(journal.EnumerateArray(), e =>
            e.GetProperty("email").GetString() == "api-generic-missing@example.com" &&
            e.GetProperty("deliveryStatus").GetString() == "UnknownEmail");
    }

    [Fact]
    public async Task Forgot_password_throttles_same_normalized_email()
    {
        var client = _factory.CreateClient();
        const string email = "api-throttle@example.com";
        await RegisterAndLoginAsync(client, email, "Tutor");

        var first = await client.PostAsJsonAsync("/api/auth/forgot-password", new { email = "API-Throttle@Example.com" });
        var second = await client.PostAsJsonAsync("/api/auth/forgot-password", new { email = email });

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        var firstPayload = await first.Content.ReadFromJsonAsync<JsonElement>();
        var secondPayload = await second.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(firstPayload.TryGetProperty("devResetLink", out _));
        Assert.False(secondPayload.TryGetProperty("devResetLink", out _));
        Assert.Single(
            _factory.EmailSender.Sent,
            s => s.Email.Equals(email, StringComparison.OrdinalIgnoreCase));

        var admin = Authed(_factory, TestJwt.Create("Admin", 1));
        var journal = await admin.GetFromJsonAsync<JsonElement>("/api/admin/password-reset-requests?page=1&pageSize=200");
        Assert.Equal(1, journal.EnumerateArray().Count(e =>
            e.GetProperty("email").GetString() == email));
    }

    private static Dictionary<string, string> ParseQuery(string query)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var pair in query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = pair.Split('=', 2);
            result[Uri.UnescapeDataString(parts[0])] = parts.Length > 1
                ? Uri.UnescapeDataString(parts[1].Replace('+', ' '))
                : string.Empty;
        }
        return result;
    }
}
