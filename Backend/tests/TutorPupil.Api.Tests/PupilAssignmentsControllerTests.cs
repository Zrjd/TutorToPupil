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

public class PupilAssignmentsControllerTests : IClassFixture<ApiFactory>
{
    private const int UserId = 1;

    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    public PupilAssignmentsControllerTests(ApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
        SeedLinkedPupil();
    }

    private void SeedLinkedPupil()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        if (db.Pupils.Any(p => p.UserId == UserId))
        {
            return;
        }

        db.Pupils.Add(new PupilEntity
        {
            Name = "Test Pupil", Grade = 1, ContactInfo = string.Empty, UserId = UserId
        });
        db.SaveChanges();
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
    public async Task Get_assignments_returns_200()
    {
        Authorize("Pupil");

        var response = await _client.GetAsync("/api/pupil/assignments");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Get_assignment_returns_404_when_missing()
    {
        Authorize("Pupil");

        var response = await _client.GetAsync("/api/pupil/assignments/99999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Submit_vocabulary_returns_404_when_assignment_missing()
    {
        Authorize("Pupil");

        var response = await _client.PostAsJsonAsync(
            "/api/pupil/assignments/99999/submissions/vocabulary", new
            {
                answers = new[] { new { itemId = 1, givenText = "кошка" } }
            });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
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
    public async Task Get_submission_returns_404_when_missing()
    {
        Authorize("Pupil");

        var response = await _client.GetAsync("/api/pupil/submissions/99999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Submit_vocabulary_returns_200_with_checked_answers()
    {
        Authorize("Pupil");

        int assignmentId;
        int itemId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var pupil = await db.Pupils.FirstAsync(p => p.UserId == UserId);
            var tutor = new TutorEntity { Name = "Test Tutor", Subject = "English" };
            db.Tutors.Add(tutor);
            await db.SaveChangesAsync();
            db.TutorStudentLinks.Add(new TutorStudentLinkEntity
            {
                TutorId = tutor.Id,
                PupilId = pupil.Id,
                IsActive = true,
                StartedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();

            var exercise = new ExerciseEntity
            {
                TutorId = tutor.Id,
                Type = ExerciseTypes.Vocabulary,
                Title = "Animals",
                SchemaVersion = 1,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            db.Exercises.Add(exercise);
            await db.SaveChangesAsync();

            var item = new VocabularyItemEntity
            {
                ExerciseId = exercise.Id, Order = 1, Word = "cat", Translation = "кошка"
            };
            db.VocabularyItems.Add(item);

            var assignment = new AssignmentEntity
            {
                ExerciseId = exercise.Id,
                TutorId = tutor.Id,
                PupilId = pupil.Id,
                AssignedAt = DateTime.UtcNow
            };
            db.Assignments.Add(assignment);
            await db.SaveChangesAsync();

            assignmentId = assignment.Id;
            itemId = item.Id;
        }

        var response = await _client.PostAsJsonAsync(
            $"/api/pupil/assignments/{assignmentId}/submissions/vocabulary", new
            {
                answers = new[] { new { itemId, givenText = " кошка " } }
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, result.GetProperty("submission").GetProperty("score").GetInt32());
        Assert.Equal(1, result.GetProperty("submission").GetProperty("maxScore").GetInt32());
        Assert.Equal(1, result.GetProperty("submission").GetProperty("attemptNumber").GetInt32());
        Assert.True(result.GetProperty("answers")[0].GetProperty("isCorrect").GetBoolean());
    }

    private void Authorize(string role)
    {
        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", TestJwt.Create(role, userId: 1));
    }
}
