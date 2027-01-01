using Microsoft.EntityFrameworkCore;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Services;
using TutorPupil.Infrastructure.Data;
using TutorPupil.Infrastructure.Entities;

namespace TutorPupil.Infrastructure.Tests;

public class DictionaryRepositoryTests
{
    private const int UserId = 7;
    private const int OtherUserId = 8;

    private static async Task<(AppDbContext Db, DictionaryRepository Repository, TutorEntity Tutor)>
        CreateAsync()
    {
        var db = TestDbContextFactory.Create();
        var tutor = new TutorEntity { Name = "Anna", Subject = "English", UserId = UserId };
        db.Tutors.Add(tutor);
        await db.SaveChangesAsync();

        return (db, new DictionaryRepository(db), tutor);
    }

    private static DictionaryEntryEntity Entry(
        int? tutorId, string word, params string[] translations) =>
        new()
        {
            TutorId = tutorId,
            SourceLanguage = "en",
            TargetLanguage = "ru",
            Word = word,
            Translations = translations
                .Select((text, index) => new DictionaryEntryTranslationEntity
                {
                    Text = text,
                    Ordinal = index + 1
                })
                .ToList(),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

    [Fact]
    public async Task CreateAsync_persists_entry_with_normalized_languages_and_variants()
    {
        var (db, repository, _) = await CreateAsync();
        await using var _db = db;

        var result = await repository.CreateAsync(UserId, new CreateDictionaryEntryRequest(
            "EN", "RU", " cat ", new[] { " кошка ", "кот", "кошка" }, null, null));

        Assert.True(result.IsSuccess);
        Assert.Equal("en", result.Value!.SourceLanguage);
        Assert.Equal("ru", result.Value.TargetLanguage);
        Assert.Equal("cat", result.Value.Word);
        Assert.Equal(new[] { "кошка", "кот" }, result.Value.Translations);
        Assert.False(result.Value.IsShared);
    }

    [Fact]
    public async Task GetAsync_returns_own_and_shared_entries_only()
    {
        var (db, repository, tutor) = await CreateAsync();
        await using var _db = db;

        var otherTutor = new TutorEntity { Name = "Bob", Subject = "German", UserId = OtherUserId };
        _db.Tutors.Add(otherTutor);
        await _db.SaveChangesAsync();

        _db.DictionaryEntries.AddRange(
            Entry(tutor.Id, "own", "свой"),
            Entry(null, "shared", "общий"),
            Entry(otherTutor.Id, "foreign", "чужой"));
        await _db.SaveChangesAsync();

        var result = await repository.GetAsync(UserId, null, null, null, false);

        Assert.True(result.IsSuccess);
        Assert.Equal(new[] { "own", "shared" }, result.Value!.Select(e => e.Word).OrderBy(w => w));
        Assert.Contains(result.Value, e => e.IsShared);
    }

    [Fact]
    public async Task GetAsync_filters_by_language_and_query_and_archived()
    {
        var (db, repository, tutor) = await CreateAsync();
        await using var _db = db;

        _db.DictionaryEntries.AddRange(
            Entry(tutor.Id, "cat", "кошка"),
            new DictionaryEntryEntity
            {
                TutorId = tutor.Id, SourceLanguage = "de", TargetLanguage = "ru",
                Word = "Katze", Translations = new List<DictionaryEntryTranslationEntity>
                {
                    new() { Text = "кошка", Ordinal = 1 }
                },
                CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
            },
            new DictionaryEntryEntity
            {
                TutorId = tutor.Id, SourceLanguage = "en", TargetLanguage = "ru",
                Word = "dog", Translations = new List<DictionaryEntryTranslationEntity>
                {
                    new() { Text = "собака", Ordinal = 1 }
                },
                IsArchived = true,
                CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
            });
        await _db.SaveChangesAsync();

        var byLanguage = await repository.GetAsync(UserId, "EN", "ru", null, false);
        var archived = await repository.GetAsync(UserId, null, null, null, true);
        var byQuery = await repository.GetAsync(UserId, null, null, "кош", false);
        var byTranslation = await repository.GetAsync(UserId, null, null, "собак", true);

        Assert.Equal(new[] { "cat" }, byLanguage.Value!.Select(e => e.Word));
        Assert.Equal(3, archived.Value!.Count);
        Assert.Equal(new[] { "cat", "Katze" }, byQuery.Value!.Select(e => e.Word).OrderBy(w => w));
        Assert.Equal(new[] { "dog" }, byTranslation.Value!.Select(e => e.Word));
    }

    [Fact]
    public async Task GetAsync_supports_scope_and_limit()
    {
        var (db, repository, tutor) = await CreateAsync();
        await using var _db = db;

        var otherTutor = new TutorEntity { Name = "Bob", Subject = "German", UserId = OtherUserId };
        _db.Tutors.Add(otherTutor);
        await _db.SaveChangesAsync();

        _db.DictionaryEntries.AddRange(
            Entry(tutor.Id, "own", "свой"),
            Entry(null, "shared", "общий"),
            Entry(otherTutor.Id, "foreign", "чужой"));
        await _db.SaveChangesAsync();

        var shared = await repository.GetAsync(UserId, null, null, null, false, "shared");
        var personal = await repository.GetAsync(UserId, null, null, null, false, "personal");
        var limited = await repository.GetAsync(UserId, null, null, null, false, "shared", 1);
        var invalid = await repository.GetAsync(UserId, null, null, null, false, "unknown");

        Assert.Equal(new[] { "shared" }, shared.Value!.Select(e => e.Word));
        Assert.Equal(new[] { "own" }, personal.Value!.Select(e => e.Word));
        Assert.Single(limited.Value!);
        Assert.Equal(ServiceErrorKind.Conflict, invalid.Error);
    }

    [Fact]
    public async Task GetByIdAsync_returns_own_and_shared_and_hides_foreign()
    {
        var (db, repository, tutor) = await CreateAsync();
        await using var _db = db;

        var otherTutor = new TutorEntity { Name = "Bob", Subject = "German", UserId = OtherUserId };
        _db.Tutors.Add(otherTutor);
        await _db.SaveChangesAsync();

        var own = Entry(tutor.Id, "own", "own");
        var shared = Entry(null, "shared", "shared");
        var foreign = Entry(otherTutor.Id, "foreign", "foreign");
        _db.DictionaryEntries.AddRange(own, shared, foreign);
        await _db.SaveChangesAsync();

        var ownResult = await repository.GetByIdAsync(UserId, own.Id);
        var sharedResult = await repository.GetByIdAsync(UserId, shared.Id);
        var foreignResult = await repository.GetByIdAsync(UserId, foreign.Id);

        Assert.True(ownResult.IsSuccess);
        Assert.False(ownResult.Value!.IsShared);
        Assert.True(sharedResult.IsSuccess);
        Assert.True(sharedResult.Value!.IsShared);
        Assert.Equal(ServiceErrorKind.NotFound, foreignResult.Error);
    }

    [Fact]
    public async Task UpdateAsync_replaces_translations()
    {
        var (db, repository, _) = await CreateAsync();
        await using var _db = db;

        var created = await repository.CreateAsync(UserId, new CreateDictionaryEntryRequest(
            "en", "ru", "dog", new[] { "собака" }, null, null));

        var updated = await repository.UpdateAsync(
            UserId, created.Value!.Id, new UpdateDictionaryEntryRequest(
                "en", "ru", "dog", new[] { "пёс", "собачка", "собака" }, null, null));

        Assert.True(updated.IsSuccess);
        Assert.Equal(new[] { "пёс", "собачка", "собака" }, updated.Value!.Translations);
    }

    [Fact]
    public async Task UpdateAsync_rejects_shared_and_foreign_entries()
    {
        var (db, repository, _) = await CreateAsync();
        await using var _db = db;

        var otherTutor = new TutorEntity { Name = "Bob", Subject = "German", UserId = OtherUserId };
        _db.Tutors.Add(otherTutor);
        await _db.SaveChangesAsync();

        var shared = Entry(null, "shared", "общий");
        var foreign = Entry(otherTutor.Id, "foreign", "чужой");
        _db.DictionaryEntries.AddRange(shared, foreign);
        await _db.SaveChangesAsync();

        var sharedResult = await repository.UpdateAsync(
            UserId, shared.Id, new UpdateDictionaryEntryRequest("en", "ru", "new", new[] { "новый" }, null, null));
        var foreignResult = await repository.UpdateAsync(
            UserId, foreign.Id, new UpdateDictionaryEntryRequest("en", "ru", "new", new[] { "новый" }, null, null));

        Assert.Equal(ServiceErrorKind.Forbidden, sharedResult.Error);
        Assert.Equal(ServiceErrorKind.NotFound, foreignResult.Error);
    }

    [Fact]
    public async Task CreateAsync_rejects_foreign_uploaded_image_and_accepts_own()
    {
        var (db, repository, tutor) = await CreateAsync();
        await using var _db = db;

        var other = new TutorEntity { Name = "Bob", Subject = "German", UserId = OtherUserId };
        _db.Tutors.Add(other);
        await _db.SaveChangesAsync();
        var ownMedia = new MediaFileEntity
        {
            TutorId = tutor.Id,
            StorageKey = "own-key",
            ContentType = "image/png",
            SizeBytes = 10,
            OriginalFileName = "cat.png",
            CreatedAt = DateTime.UtcNow
        };
        var foreignMedia = new MediaFileEntity
        {
            TutorId = other.Id,
            StorageKey = "foreign-key",
            ContentType = "image/png",
            SizeBytes = 10,
            OriginalFileName = "dog.png",
            CreatedAt = DateTime.UtcNow
        };
        _db.MediaFiles.AddRange(ownMedia, foreignMedia);
        await _db.SaveChangesAsync();

        var foreign = await repository.CreateAsync(UserId, new CreateDictionaryEntryRequest(
            "en", "ru", "cat", new[] { "кошка" }, foreignMedia.Id, null));
        var own = await repository.CreateAsync(UserId, new CreateDictionaryEntryRequest(
            "en", "ru", "cat", new[] { "кошка" }, ownMedia.Id, null));

        Assert.Equal(ServiceErrorKind.NotFound, foreign.Error);
        Assert.True(own.IsSuccess);
        Assert.Equal(ownMedia.Id, own.Value!.ImageMediaFileId);
    }

    [Fact]
    public async Task ArchiveAsync_twice_returns_conflict()
    {
        var (db, repository, _) = await CreateAsync();
        await using var _db = db;

        var created = await repository.CreateAsync(UserId, new CreateDictionaryEntryRequest(
            "en", "ru", "cat", new[] { "кошка" }, null, null));

        var first = await repository.ArchiveAsync(UserId, created.Value!.Id);
        var second = await repository.ArchiveAsync(UserId, created.Value.Id);

        Assert.True(first.IsSuccess);
        Assert.Equal(ServiceErrorKind.Conflict, second.Error);
    }
}
