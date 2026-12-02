using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TutorPupil.Infrastructure.Data;
using TutorPupil.Infrastructure.Entities;

namespace TutorPupil.Api.Tests;

public class ExercisesControllerTests : IClassFixture<ApiFactory>
{
    private const int UserId = 1;

    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    public ExercisesControllerTests(ApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
        SeedLinkedTutor();
    }

    private void SeedLinkedTutor()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        if (db.Tutors.Any(t => t.UserId == UserId))
        {
            return;
        }

        db.Tutors.Add(new TutorEntity { Name = "Test Tutor", Subject = "English", UserId = UserId });
        db.SaveChanges();
    }

    [Fact]
    public async Task Get_without_token_returns_401()
    {
        var response = await _client.GetAsync("/api/exercises");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Get_with_pupil_role_returns_403()
    {
        Authorize("Pupil");

        var response = await _client.GetAsync("/api/exercises");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Create_vocabulary_returns_201_and_is_readable()
    {
        Authorize("Tutor");

        var response = await _client.PostAsJsonAsync("/api/exercises/vocabulary", new
        {
            title = "Animals",
            items = new[]
            {
                new { word = "cat", translation = "кошка", imageMediaFileId = (int?)null, externalImageUrl = "https://example.com/cat.png" },
                new { word = "dog", translation = "собака", imageMediaFileId = (int?)null, externalImageUrl = (string?)null }
            }
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var created = await response.Content.ReadFromJsonAsync<JsonElement>();
        var id = created.GetProperty("id").GetInt32();
        Assert.Equal("Vocabulary", created.GetProperty("type").GetString());

        var detail = await _client.GetFromJsonAsync<JsonElement>($"/api/exercises/{id}");
        Assert.Equal("Animals", detail.GetProperty("exercise").GetProperty("title").GetString());
        Assert.Equal(2, detail.GetProperty("vocabularyItems").GetArrayLength());
    }

    [Fact]
    public async Task Create_vocabulary_with_two_image_sources_returns_400()
    {
        Authorize("Tutor");

        var response = await _client.PostAsJsonAsync("/api/exercises/vocabulary", new
        {
            title = "Animals",
            items = new[]
            {
                new
                {
                    word = "cat",
                    translation = "кошка",
                    imageMediaFileId = 1,
                    externalImageUrl = "https://example.com/cat.png"
                }
            }
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_gap_fill_with_wrong_blank_count_returns_400()
    {
        Authorize("Tutor");

        var response = await _client.PostAsJsonAsync("/api/exercises/gap-fill", new
        {
            title = "Routine",
            items = new[]
            {
                new
                {
                    text = "I ___ to ___ every day.",
                    blanks = new[] { new { acceptedAnswers = new[] { "go" } } }
                }
            }
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_sentence_build_returns_201()
    {
        Authorize("Tutor");

        var response = await _client.PostAsJsonAsync("/api/exercises/sentence-build", new
        {
            title = "Wants",
            items = new[]
            {
                new
                {
                    translation = "Я хочу пить",
                    words = new[]
                    {
                        new { word = "I", answerPosition = (int?)1 },
                        new { word = "want", answerPosition = (int?)2 },
                        new { word = "cold", answerPosition = (int?)null }
                    }
                }
            }
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Get_unknown_exercise_returns_404()
    {
        Authorize("Tutor");

        var response = await _client.GetAsync("/api/exercises/99999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Update_vocabulary_returns_501_while_stubbed()
    {
        Authorize("Tutor");

        var response = await _client.PutAsJsonAsync("/api/exercises/vocabulary/1", new
        {
            title = "Animals",
            items = new[]
            {
                new { word = "cat", translation = "кошка", imageMediaFileId = (int?)null, externalImageUrl = (string?)null }
            }
        });

        Assert.Equal(HttpStatusCode.NotImplemented, response.StatusCode);
    }

    [Fact]
    public async Task Update_vocabulary_with_invalid_body_returns_400()
    {
        Authorize("Tutor");

        var response = await _client.PutAsJsonAsync("/api/exercises/vocabulary/1", new
        {
            title = "",
            items = Array.Empty<object>()
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Archive_returns_501_while_stubbed()
    {
        Authorize("Tutor");

        var response = await _client.PostAsync("/api/exercises/1/archive", null);

        Assert.Equal(HttpStatusCode.NotImplemented, response.StatusCode);
    }

    [Fact]
    public async Task Unarchive_returns_501_while_stubbed()
    {
        Authorize("Tutor");

        var response = await _client.PostAsync("/api/exercises/1/unarchive", null);

        Assert.Equal(HttpStatusCode.NotImplemented, response.StatusCode);
    }

    private void Authorize(string role)
    {
        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", TestJwt.Create(role, UserId));
    }
}
