using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TutorPupil.Application.Services;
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
    public async Task Update_vocabulary_returns_200_with_replaced_content()
    {
        Authorize("Tutor");

        var createResponse = await _client.PostAsJsonAsync("/api/exercises/vocabulary", new
        {
            title = "Animals",
            items = new[]
            {
                new { word = "cat", translation = "кошка", imageMediaFileId = (int?)null, externalImageUrl = (string?)null }
            }
        });
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var created = await createResponse.Content.ReadFromJsonAsync<JsonElement>();
        var id = created.GetProperty("id").GetInt32();

        var response = await _client.PutAsJsonAsync($"/api/exercises/vocabulary/{id}", new
        {
            title = "Weather",
            items = new[]
            {
                new { word = "rain", translation = "дождь", imageMediaFileId = (int?)null, externalImageUrl = (string?)null },
                new { word = "snow", translation = "снег", imageMediaFileId = (int?)null, externalImageUrl = (string?)null }
            }
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Weather", updated.GetProperty("title").GetString());

        var detail = await _client.GetFromJsonAsync<JsonElement>($"/api/exercises/{id}");
        var items = detail.GetProperty("vocabularyItems");
        Assert.Equal(2, items.GetArrayLength());
        Assert.Equal("rain", items[0].GetProperty("word").GetString());
        Assert.Equal("snow", items[1].GetProperty("word").GetString());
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
    public async Task Update_gap_fill_returns_200_with_replaced_content()
    {
        Authorize("Tutor");

        var createResponse = await _client.PostAsJsonAsync("/api/exercises/gap-fill", new
        {
            title = "Routine",
            items = new[]
            {
                new
                {
                    text = "I ___ here.",
                    blanks = new[] { new { acceptedAnswers = new[] { "live" } } }
                }
            }
        });
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var created = await createResponse.Content.ReadFromJsonAsync<JsonElement>();
        var id = created.GetProperty("id").GetInt32();

        var response = await _client.PutAsJsonAsync($"/api/exercises/gap-fill/{id}", new
        {
            title = "Daily",
            items = new[]
            {
                new
                {
                    text = "We ___ there.",
                    blanks = new[] { new { acceptedAnswers = new[] { "go", "walk" } } }
                },
                new
                {
                    text = "She ___ home.",
                    blanks = new[] { new { acceptedAnswers = new[] { "is" } } }
                }
            }
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Daily", updated.GetProperty("title").GetString());

        var detail = await _client.GetFromJsonAsync<JsonElement>($"/api/exercises/{id}");
        var items = detail.GetProperty("gapFillItems");
        Assert.Equal(2, items.GetArrayLength());
        Assert.Equal("We ___ there.", items[0].GetProperty("text").GetString());

        var blanks = detail.GetProperty("gapFillBlanks");
        Assert.Equal(2, blanks.GetArrayLength());
        Assert.Equal(1, blanks[0].GetProperty("position").GetInt32());
        Assert.Equal("[\"go\",\"walk\"]", blanks[0].GetProperty("acceptedAnswers").GetString());
    }

    [Fact]
    public async Task Update_sentence_build_returns_200_with_replaced_content()
    {
        Authorize("Tutor");

        var createResponse = await _client.PostAsJsonAsync("/api/exercises/sentence-build", new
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
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var created = await createResponse.Content.ReadFromJsonAsync<JsonElement>();
        var id = created.GetProperty("id").GetInt32();

        var response = await _client.PutAsJsonAsync($"/api/exercises/sentence-build/{id}", new
        {
            title = "Walks",
            items = new[]
            {
                new
                {
                    translation = "Я иду домой",
                    words = new[]
                    {
                        new { word = "I", answerPosition = (int?)1 },
                        new { word = "go", answerPosition = (int?)2 },
                        new { word = "home", answerPosition = (int?)3 }
                    }
                }
            }
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Walks", updated.GetProperty("title").GetString());

        var detail = await _client.GetFromJsonAsync<JsonElement>($"/api/exercises/{id}");
        var items = detail.GetProperty("sentenceBuildItems");
        Assert.Equal(1, items.GetArrayLength());
        Assert.Equal("Я иду домой", items[0].GetProperty("translation").GetString());

        var words = detail.GetProperty("sentenceBuildWords");
        Assert.Equal(3, words.GetArrayLength());
        Assert.Equal("I", words[0].GetProperty("word").GetString());
        Assert.Equal(1, words[0].GetProperty("bankOrder").GetInt32());
        Assert.Equal(1, words[0].GetProperty("answerPosition").GetInt32());
    }

    [Fact]
    public async Task Archive_returns_204_and_marks_exercise_archived()
    {
        var id = await CreateVocabularyExerciseAsync("Archive me");

        var response = await _client.PostAsync($"/api/exercises/{id}/archive", null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var exercise = await db.Exercises.SingleAsync(e => e.Id == id);
        Assert.True(exercise.IsArchived);
    }

    [Fact]
    public async Task Archive_returns_404_for_missing_exercise()
    {
        Authorize("Tutor");

        var response = await _client.PostAsync("/api/exercises/999999/archive", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Unarchive_returns_204_and_clears_archive_flag()
    {
        var id = await CreateVocabularyExerciseAsync("Unarchive me");
        using (var seedScope = _factory.Services.CreateScope())
        {
            var seedDb = seedScope.ServiceProvider.GetRequiredService<AppDbContext>();
            var seedExercise = await seedDb.Exercises.SingleAsync(e => e.Id == id);
            seedExercise.IsArchived = true;
            await seedDb.SaveChangesAsync();
        }

        var response = await _client.PostAsync($"/api/exercises/{id}/unarchive", null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var exercise = await db.Exercises.SingleAsync(e => e.Id == id);
        Assert.False(exercise.IsArchived);
    }

    [Fact]
    public async Task Publish_unpublish_and_public_catalog_flow()
    {
        var id = await CreateVocabularyExerciseAsync("Public API " + Guid.NewGuid().ToString("N"));

        var publish = await _client.PostAsync($"/api/exercises/{id}/publish", null);
        Assert.Equal(HttpStatusCode.NoContent, publish.StatusCode);
        var again = await _client.PostAsync($"/api/exercises/{id}/publish", null);
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);

        var list = await _client.GetFromJsonAsync<JsonElement>("/api/public/exercises");
        Assert.Contains(list.EnumerateArray(), e =>
            e.GetProperty("id").GetInt32() == id && e.GetProperty("isPublic").GetBoolean());
        var detail = await _client.GetAsync($"/api/public/exercises/{id}");
        Assert.Equal(HttpStatusCode.OK, detail.StatusCode);

        var unpublish = await _client.PostAsync($"/api/exercises/{id}/unpublish", null);
        Assert.Equal(HttpStatusCode.NoContent, unpublish.StatusCode);
        var hidden = await _client.GetAsync($"/api/public/exercises/{id}");
        Assert.Equal(HttpStatusCode.NotFound, hidden.StatusCode);
        var listAfter = await _client.GetFromJsonAsync<JsonElement>("/api/public/exercises");
        Assert.DoesNotContain(listAfter.EnumerateArray(), e => e.GetProperty("id").GetInt32() == id);
    }

    [Fact]
    public async Task Public_catalog_requires_authentication()
    {
        var anonymous = _factory.CreateClient();

        var list = await anonymous.GetAsync("/api/public/exercises");
        var detail = await anonymous.GetAsync("/api/public/exercises/1");

        Assert.Equal(HttpStatusCode.Unauthorized, list.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, detail.StatusCode);
    }

    [Fact]
    public async Task Private_exercise_returns_404_from_public_catalog()
    {
        var id = await CreateVocabularyExerciseAsync("Private " + Guid.NewGuid().ToString("N"));

        var response = await _client.GetAsync($"/api/public/exercises/{id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Tutor_can_assign_public_exercise_of_another_tutor()
    {
        Authorize("Tutor");
        int pupilId;
        int exerciseId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var tutor = await db.Tutors.FirstAsync(t => t.UserId == UserId);
            var owner = new TutorEntity { Name = "Owner", Subject = "English", UserId = 777 };
            db.Tutors.Add(owner);
            await db.SaveChangesAsync();
            var pupil = new PupilEntity
            {
                Name = "Linked Pupil", Grade = 5, ContactInfo = string.Empty, UserId = 778
            };
            db.Pupils.Add(pupil);
            await db.SaveChangesAsync();
            db.TutorStudentLinks.Add(new TutorStudentLinkEntity
            {
                TutorId = tutor.Id,
                PupilId = pupil.Id,
                IsActive = true,
                StartedAt = DateTime.UtcNow
            });
            var exercise = new ExerciseEntity
            {
                TutorId = owner.Id,
                Type = ExerciseTypes.Vocabulary,
                SchemaVersion = 1,
                Title = "Shared Public",
                IsPublic = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            db.Exercises.Add(exercise);
            await db.SaveChangesAsync();
            pupilId = pupil.Id;
            exerciseId = exercise.Id;
        }

        var response = await _client.PostAsJsonAsync("/api/tutor/assignments/individual", new
        {
            pupilId,
            exerciseId
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(pupilId, created.GetProperty("pupilId").GetInt32());
    }

    private async Task<int> CreateVocabularyExerciseAsync(string title)
    {
        Authorize("Tutor");

        var response = await _client.PostAsJsonAsync("/api/exercises/vocabulary", new
        {
            title,
            items = new[]
            {
                new { word = "cat", translation = "кошка", imageMediaFileId = (int?)null, externalImageUrl = (string?)null }
            }
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<JsonElement>();
        return created.GetProperty("id").GetInt32();
    }

    private void Authorize(string role)
    {
        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", TestJwt.Create(role, UserId));
    }
}
