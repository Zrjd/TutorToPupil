using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TutorPupil.Infrastructure.Data;
using TutorPupil.Infrastructure.Entities;

namespace TutorPupil.Api.Tests;

public class DictionaryControllerTests : IClassFixture<ApiFactory>
{
    private const int UserId = 1;

    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    public DictionaryControllerTests(ApiFactory factory)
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
        var response = await _client.GetAsync("/api/dictionary");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Get_with_pupil_role_returns_403()
    {
        Authorize("Pupil");

        var response = await _client.GetAsync("/api/dictionary");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Create_returns_201_and_entry_is_listed()
    {
        Authorize("Tutor");

        var response = await _client.PostAsJsonAsync("/api/dictionary", new
        {
            sourceLanguage = "EN",
            targetLanguage = "RU",
            word = "cat",
            translations = new[] { "кошка" },
            imageMediaFileId = (int?)null,
            externalImageUrl = "https://example.com/cat.png"
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var created = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("en", created.GetProperty("sourceLanguage").GetString());
        Assert.False(created.GetProperty("isShared").GetBoolean());

        var list = await _client.GetFromJsonAsync<JsonElement>("/api/dictionary?sourceLanguage=en&targetLanguage=ru");
        Assert.Contains(list.EnumerateArray(), e => e.GetProperty("word").GetString() == "cat");
    }

    [Fact]
    public async Task Create_with_invalid_language_returns_400()
    {
        Authorize("Tutor");

        var response = await _client.PostAsJsonAsync("/api/dictionary", new
        {
            sourceLanguage = "e",
            targetLanguage = "ru",
            word = "cat",
            translations = new[] { "кошка" },
            imageMediaFileId = (int?)null,
            externalImageUrl = (string?)null
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetById_returns_created_entry_with_translations()
    {
        Authorize("Tutor");

        var created = await _client.PostAsJsonAsync("/api/dictionary", new
        {
            sourceLanguage = "en",
            targetLanguage = "ru",
            word = "dog",
            translations = new[] { "собака", "пёс" },
            imageMediaFileId = (int?)null,
            externalImageUrl = (string?)null
        });
        var createdBody = await created.Content.ReadFromJsonAsync<JsonElement>();
        var id = createdBody.GetProperty("id").GetInt32();

        var response = await _client.GetAsync($"/api/dictionary/{id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var entry = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("dog", entry.GetProperty("word").GetString());
        Assert.Equal(new[] { "собака", "пёс" }, entry.GetProperty("translations").EnumerateArray().Select(t => t.GetString()).ToArray());
    }

    [Fact]
    public async Task GetById_missing_entry_returns_404()
    {
        Authorize("Tutor");

        var response = await _client.GetAsync("/api/dictionary/9999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Update_missing_entry_returns_404()
    {
        Authorize("Tutor");

        var response = await _client.PutAsJsonAsync("/api/dictionary/9999", new
        {
            sourceLanguage = "en",
            targetLanguage = "ru",
            word = "cat",
            translations = new[] { "кошка" },
            imageMediaFileId = (int?)null,
            externalImageUrl = (string?)null
        });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Create_vocabulary_from_dictionary_returns_201()
    {
        Authorize("Tutor");
        var entryId = await SeedSharedEntry();

        var response = await _client.PostAsJsonAsync("/api/exercises/vocabulary", new
        {
            title = "Animals",
            sourceLanguage = "en",
            targetLanguage = "ru",
            items = new[] { new { dictionaryEntryId = entryId } }
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    private async Task<int> SeedSharedEntry()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var existing = await db.DictionaryEntries.FirstOrDefaultAsync(e => e.Word == "shared-cat");
        if (existing is not null)
        {
            return existing.Id;
        }

        var entry = new DictionaryEntryEntity
        {
            TutorId = null,
            SourceLanguage = "en",
            TargetLanguage = "ru",
            Word = "shared-cat",
            Translations = new List<DictionaryEntryTranslationEntity> { new() { Text = "общая кошка", Ordinal = 1 } },
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        db.DictionaryEntries.Add(entry);
        await db.SaveChangesAsync();

        return entry.Id;
    }

    private void Authorize(string role)
    {
        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", TestJwt.Create(role, userId: UserId));
    }
}
