using Microsoft.EntityFrameworkCore;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Services;
using TutorPupil.Infrastructure.Data;
using TutorPupil.Infrastructure.Entities;

namespace TutorPupil.Infrastructure.Tests;

public class ExerciseRepositoryTests
{
    private const int UserId = 7;

    private static async Task<(AppDbContext Db, ExerciseRepository Repository, TutorEntity Tutor)> CreateAsync()
    {
        var db = TestDbContextFactory.Create();
        var tutor = new TutorEntity { Name = "Anna", Subject = "English", UserId = UserId };
        db.Tutors.Add(tutor);
        await db.SaveChangesAsync();

        return (db, new ExerciseRepository(db), tutor);
    }

    [Fact]
    public async Task CreateVocabularyAsync_persists_items_in_order()
    {
        var (db, repository, tutor) = await CreateAsync();
        await using var _db = db;

        _db.MediaFiles.Add(new MediaFileEntity
        {
            Id = 3,
            TutorId = tutor.Id,
            StorageKey = "dog-key",
            ContentType = "image/png",
            SizeBytes = 10,
            OriginalFileName = "dog.png",
            CreatedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();

        var created = await repository.CreateVocabularyAsync(UserId, new CreateVocabularyExerciseRequest(
            "Animals",
            new List<CreateVocabularyItemRequest>
            {
                new("cat", new[] { "кошка" }, null, "https://example.com/cat.png"),
                new("dog", new[] { "собака" }, 3, null)
            }));

        Assert.True(created.IsSuccess);
        Assert.Equal("Vocabulary", created.Value!.Type);
        Assert.Equal(1, created.Value.SchemaVersion);

        var items = await _db.VocabularyItems.OrderBy(i => i.Order).ToListAsync();
        Assert.Equal(new[] { "cat", "dog" }, items.Select(i => i.Word));
        Assert.Equal(new[] { 1, 2 }, items.Select(i => i.Order));
        Assert.Equal("https://example.com/cat.png", items[0].ExternalImageUrl);
        Assert.Equal(3, items[1].ImageMediaFileId);
    }

    [Fact]
    public async Task CreateVocabularyAsync_returns_forbidden_when_account_is_not_linked()
    {
        var (db, repository, _) = await CreateAsync();
        await using var _db = db;

        var created = await repository.CreateVocabularyAsync(999, new CreateVocabularyExerciseRequest(
            "Animals",
            new List<CreateVocabularyItemRequest> { new("cat", new[] { "кошка" }, null, null) }));

        Assert.Equal(ServiceErrorKind.Forbidden, created.Error);
        Assert.Equal(0, await _db.Exercises.CountAsync());
    }

    [Fact]
    public async Task CreateGapFillAsync_stores_blanks_with_positions_and_accepted_answers()
    {
        var (db, repository, _) = await CreateAsync();
        await using var _db = db;

        var created = await repository.CreateGapFillAsync(UserId, new CreateGapFillExerciseRequest(
            "Routine",
            new List<CreateGapFillItemRequest>
            {
                new("I ___ to ___ every day.", new List<CreateGapFillBlankRequest>
                {
                    new(new List<string> { "go", "walk" }),
                    new(new List<string> { "school", "work" })
                },
                new List<string> { "run", "sleep" })
            }));

        Assert.NotNull(created);

        var items = await _db.GapFillItems.ToListAsync();
        Assert.Equal("[\"run\",\"sleep\"]", items[0].Distractors);

        var blanks = await _db.GapFillBlanks.OrderBy(b => b.Position).ToListAsync();
        Assert.Equal(new[] { 1, 2 }, blanks.Select(b => b.Position));
        Assert.Equal("[\"go\",\"walk\"]", blanks[0].AcceptedAnswers);
    }

    [Fact]
    public async Task CreateSentenceBuildAsync_splits_original_and_appends_distractors()
    {
        var (db, repository, _) = await CreateAsync();
        await using var _db = db;

        var created = await repository.CreateSentenceBuildAsync(UserId, new CreateSentenceBuildExerciseRequest(
            "Wants",
            new List<CreateSentenceBuildItemRequest>
            {
                new("I want to drink", "Я хочу пить", new List<string> { "cold", "tea" })
            }));

        Assert.NotNull(created);

        var item = await _db.SentenceBuildItems.SingleAsync();
        Assert.Equal("I want to drink", item.Original);
        Assert.Equal("Я хочу пить", item.Translation);

        var words = await _db.SentenceBuildWords.OrderBy(w => w.BankOrder).ToListAsync();
        Assert.Equal(new[] { "I", "want", "to", "drink", "cold", "tea" }, words.Select(w => w.Word));
        Assert.Equal(new[] { 1, 2, 3, 4, 5, 6 }, words.Select(w => w.BankOrder));
        Assert.Equal(new int?[] { 1, 2, 3, 4, null, null }, words.Select(w => w.AnswerPosition));
    }

    [Fact]
    public async Task CreateSentenceBuildAsync_without_extra_words_has_only_answer_words()
    {
        var (db, repository, _) = await CreateAsync();
        await using var _db = db;

        var created = await repository.CreateSentenceBuildAsync(UserId, new CreateSentenceBuildExerciseRequest(
            "Wants",
            new List<CreateSentenceBuildItemRequest>
            {
                new("I want to drink", "Я хочу пить")
            }));

        Assert.NotNull(created);

        var words = await _db.SentenceBuildWords.OrderBy(w => w.BankOrder).ToListAsync();
        Assert.Equal(4, words.Count);
        Assert.All(words, w => Assert.NotNull(w.AnswerPosition));
    }

    [Fact]
    public async Task CreateSentenceBuildAsync_legacy_words_derive_original()
    {
        var (db, repository, _) = await CreateAsync();
        await using var _db = db;

        var created = await repository.CreateSentenceBuildAsync(UserId, new CreateSentenceBuildExerciseRequest(
            "Wants",
            new List<CreateSentenceBuildItemRequest>
            {
                new(null, "Я хочу пить", null, new List<CreateSentenceBuildWordRequest>
                {
                    new("I", 1),
                    new("cold", null),
                    new("want", 2)
                })
            }));

        Assert.NotNull(created);

        var item = await _db.SentenceBuildItems.SingleAsync();
        Assert.Equal("I want", item.Original);

        var words = await _db.SentenceBuildWords.OrderBy(w => w.BankOrder).ToListAsync();
        Assert.Equal(new[] { 1, 2, 3 }, words.Select(w => w.BankOrder));
        Assert.Equal(new int?[] { 1, null, 2 }, words.Select(w => w.AnswerPosition));
    }

    [Fact]
    public async Task GetByUserIdAsync_filters_by_type_and_archive_flag()
    {
        var (db, repository, _) = await CreateAsync();
        await using var _db = db;

        await repository.CreateVocabularyAsync(UserId, new CreateVocabularyExerciseRequest(
            "Animals",
            new List<CreateVocabularyItemRequest> { new("cat", new[] { "кошка" }, null, null) }));

        var archived = await repository.CreateGapFillAsync(UserId, new CreateGapFillExerciseRequest(
            "Old",
            new List<CreateGapFillItemRequest>
            {
                new("I ___ here.", new List<CreateGapFillBlankRequest>
                {
                    new(new List<string> { "live" })
                })
            }));
        var archivedEntity = await _db.Exercises.FindAsync(archived!.Id);
        archivedEntity!.IsArchived = true;
        await _db.SaveChangesAsync();

        var all = await repository.GetByUserIdAsync(UserId, null, includeArchived: true);
        var activeOnly = await repository.GetByUserIdAsync(UserId, null, includeArchived: false);
        var vocabularyOnly = await repository.GetByUserIdAsync(UserId, "Vocabulary", includeArchived: true);
        var otherUser = await repository.GetByUserIdAsync(999, null, includeArchived: true);

        Assert.Equal(2, all.Count);
        Assert.Single(activeOnly);
        Assert.Single(vocabularyOnly);
        Assert.Empty(otherUser);
    }

    [Fact]
    public async Task GetDetailAsync_returns_items_of_its_kind_and_null_for_other_tutor()
    {
        var (db, repository, _) = await CreateAsync();
        await using var _db = db;

        var created = await repository.CreateVocabularyAsync(UserId, new CreateVocabularyExerciseRequest(
            "Animals",
            new List<CreateVocabularyItemRequest>
            {
                new("cat", new[] { "кошка" }, null, null),
                new("dog", new[] { "собака" }, null, null)
            }));

        var detail = await repository.GetDetailAsync(UserId, created.Value!.Id);
        var foreign = await repository.GetDetailAsync(999, created.Value.Id);

        Assert.NotNull(detail);
        Assert.Equal("Vocabulary", detail!.Exercise.Type);
        Assert.Equal(new[] { "cat", "dog" }, detail.VocabularyItems!.Select(i => i.Word));
        Assert.Null(detail.GapFillItems);
        Assert.Null(detail.SentenceBuildItems);
        Assert.Null(foreign);
    }

    [Fact]
    public async Task GetDetailAsync_returns_blanks_for_gap_fill_exercise()
    {
        var (db, repository, _) = await CreateAsync();
        await using var _db = db;

        var created = await repository.CreateGapFillAsync(UserId, new CreateGapFillExerciseRequest(
            "Routine",
            new List<CreateGapFillItemRequest>
            {
                new("I ___ to school.", new List<CreateGapFillBlankRequest>
                {
                    new(new List<string> { "go" })
                })
            }));

        var detail = await repository.GetDetailAsync(UserId, created!.Id);

        Assert.NotNull(detail);
        Assert.Single(detail!.GapFillItems!);
        var blank = Assert.Single(detail.GapFillBlanks!);
        Assert.Equal(1, blank.Position);
        Assert.Null(detail.VocabularyItems);
    }

    [Fact]
    public async Task GetDetailAsync_returns_original_and_generated_words_for_sentence_build()
    {
        var (db, repository, _) = await CreateAsync();
        await using var _db = db;

        var created = await repository.CreateSentenceBuildAsync(UserId, new CreateSentenceBuildExerciseRequest(
            "Wants",
            new List<CreateSentenceBuildItemRequest>
            {
                new("I want to drink", "Я хочу пить", new List<string> { "cold" })
            }));

        var detail = await repository.GetDetailAsync(UserId, created!.Id);

        var item = Assert.Single(detail!.SentenceBuildItems!);
        Assert.Equal("I want to drink", item.Original);
        Assert.Equal("Я хочу пить", item.Translation);
        Assert.Equal(
            new[] { "I", "want", "to", "drink", "cold" },
            detail.SentenceBuildWords!.OrderBy(w => w.BankOrder).Select(w => w.Word));
    }

    [Fact]
    public async Task CreateVocabularyAsync_copies_dictionary_entry_and_stores_languages()
    {
        var (db, repository, tutor) = await CreateAsync();
        await using var _db = db;

        var shared = new DictionaryEntryEntity
        {
            TutorId = null,
            SourceLanguage = "en",
            TargetLanguage = "ru",
            Word = "cat",
            Translations = new List<DictionaryEntryTranslationEntity> { new() { Text = "кошка", Ordinal = 1 } },
            ExternalImageUrl = "https://example.com/cat.png",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        var own = new DictionaryEntryEntity
        {
            TutorId = tutor.Id,
            SourceLanguage = "en",
            TargetLanguage = "ru",
            Word = "dog",
            Translations = new List<DictionaryEntryTranslationEntity> { new() { Text = "собака", Ordinal = 1 } },
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _db.DictionaryEntries.AddRange(shared, own);
        await _db.SaveChangesAsync();

        var created = await repository.CreateVocabularyAsync(UserId, new CreateVocabularyExerciseRequest(
            "Animals",
            new List<CreateVocabularyItemRequest>
            {
                new(null, null, null, null, shared.Id),
                new(null, null, null, null, own.Id),
                new("bird", new[] { "птица" }, null, null)
            },
            "en",
            "ru"));

        Assert.True(created.IsSuccess);
        Assert.Equal("en", created.Value!.SourceLanguage);
        Assert.Equal("ru", created.Value.TargetLanguage);

        var items = await _db.VocabularyItems.OrderBy(i => i.Order).ToListAsync();
        Assert.Equal(new[] { "cat", "dog", "bird" }, items.Select(i => i.Word));
        Assert.Equal("https://example.com/cat.png", items[0].ExternalImageUrl);
        Assert.Equal("кошка", _db.VocabularyItemTranslations.Where(t => t.VocabularyItemId == items[0].Id).Select(t => t.Text).Single());
    }

    [Fact]
    public async Task CreateVocabularyAsync_rejects_unavailable_dictionary_entry()
    {
        var (db, repository, _) = await CreateAsync();
        await using var _db = db;

        var created = await repository.CreateVocabularyAsync(UserId, new CreateVocabularyExerciseRequest(
            "Animals",
            new List<CreateVocabularyItemRequest>
            {
                new(null, null, null, null, 12345)
            }));

        Assert.Equal(ServiceErrorKind.NotFound, created.Error);
        Assert.Equal(0, await _db.Exercises.CountAsync());
    }

    [Fact]
    public async Task CreateVocabularyAsync_accepts_own_uploaded_image_and_detail_exposes_public_url()
    {
        var (db, repository, tutor) = await CreateAsync();
        await using var _db = db;

        var media = new MediaFileEntity
        {
            TutorId = tutor.Id,
            StorageKey = "cat-key",
            ContentType = "image/png",
            SizeBytes = 10,
            OriginalFileName = "cat.png",
            CreatedAt = DateTime.UtcNow
        };
        _db.MediaFiles.Add(media);
        await _db.SaveChangesAsync();

        var created = await repository.CreateVocabularyAsync(UserId, new CreateVocabularyExerciseRequest(
            "Animals",
            new List<CreateVocabularyItemRequest>
            {
                new("cat", new[] { "кошка" }, media.Id, null)
            }));

        Assert.True(created.IsSuccess);
        var detail = await repository.GetDetailAsync(UserId, created.Value!.Id);
        var item = Assert.Single(detail!.VocabularyItems!);
        Assert.Equal(media.Id, item.ImageMediaFileId);
        Assert.Null(item.ExternalImageUrl);
        Assert.Equal(MediaFilePaths.PublicFile("cat-key"), item.ImageUrl);
    }

    [Fact]
    public async Task CreateVocabularyAsync_rejects_foreign_uploaded_image()
    {
        var (db, repository, _) = await CreateAsync();
        await using var _db = db;

        var other = new TutorEntity { Name = "Bob", Subject = "German", UserId = 999 };
        _db.Tutors.Add(other);
        await _db.SaveChangesAsync();
        var media = new MediaFileEntity
        {
            TutorId = other.Id,
            StorageKey = "foreign-key",
            ContentType = "image/png",
            SizeBytes = 10,
            OriginalFileName = "cat.png",
            CreatedAt = DateTime.UtcNow
        };
        _db.MediaFiles.Add(media);
        await _db.SaveChangesAsync();

        var created = await repository.CreateVocabularyAsync(UserId, new CreateVocabularyExerciseRequest(
            "Animals",
            new List<CreateVocabularyItemRequest>
            {
                new("cat", new[] { "кошка" }, media.Id, null)
            }));

        Assert.Equal(ServiceErrorKind.NotFound, created.Error);
        Assert.Equal(0, await _db.Exercises.CountAsync());
    }

    [Fact]
    public async Task UpdateVocabularyAsync_can_clear_and_replace_uploaded_image()
    {
        var (db, repository, tutor) = await CreateAsync();
        await using var _db = db;

        var media = new MediaFileEntity
        {
            TutorId = tutor.Id,
            StorageKey = "cat-key",
            ContentType = "image/png",
            SizeBytes = 10,
            OriginalFileName = "cat.png",
            CreatedAt = DateTime.UtcNow
        };
        _db.MediaFiles.Add(media);
        await _db.SaveChangesAsync();

        var created = await repository.CreateVocabularyAsync(UserId, new CreateVocabularyExerciseRequest(
            "Animals",
            new List<CreateVocabularyItemRequest> { new("cat", new[] { "кошка" }, media.Id, null) }));
        Assert.True(created.IsSuccess);

        var cleared = await repository.UpdateVocabularyAsync(UserId, created.Value!.Id,
            new CreateVocabularyExerciseRequest(
                "Animals",
                new List<CreateVocabularyItemRequest> { new("cat", new[] { "кошка" }, null, null) }));
        Assert.True(cleared.IsSuccess);
        var item = Assert.Single(await _db.VocabularyItems.ToListAsync());
        Assert.Null(item.ImageMediaFileId);
        Assert.Null(item.ExternalImageUrl);

        var replaced = await repository.UpdateVocabularyAsync(UserId, created.Value.Id,
            new CreateVocabularyExerciseRequest(
                "Animals",
                new List<CreateVocabularyItemRequest>
                {
                    new("cat", new[] { "кошка" }, null, "https://example.com/cat.png")
                }));
        Assert.True(replaced.IsSuccess);
        item = Assert.Single(await _db.VocabularyItems.ToListAsync());
        Assert.Null(item.ImageMediaFileId);
        Assert.Equal("https://example.com/cat.png", item.ExternalImageUrl);
    }

    [Fact]
    public async Task UpdateVocabularyAsync_replaces_items_and_header()
    {
        var (db, repository, _) = await CreateAsync();
        await using var _db = db;

        var created = await repository.CreateVocabularyAsync(UserId, new CreateVocabularyExerciseRequest(
            "Animals",
            new List<CreateVocabularyItemRequest> { new("cat", new[] { "кошка" }, null, null) },
            "en",
            "ru"));

        var updated = await repository.UpdateVocabularyAsync(UserId, created.Value!.Id,
            new CreateVocabularyExerciseRequest(
                "Weather",
                new List<CreateVocabularyItemRequest>
                {
                    new("rain", new[] { "дождь" }, null, "https://example.com/rain.png"),
                    new("snow", new[] { "снег" }, null, null),
                    new("wind", new[] { "ветер" }, null, null)
                },
                "DE",
                "RU"));

        Assert.True(updated.IsSuccess);
        Assert.Equal(created.Value.Id, updated.Value!.Id);
        Assert.Equal("Weather", updated.Value.Title);
        Assert.Equal("de", updated.Value.SourceLanguage);
        Assert.Equal("ru", updated.Value.TargetLanguage);
        Assert.True(updated.Value.UpdatedAt > created.Value.UpdatedAt);

        var items = await _db.VocabularyItems.OrderBy(i => i.Order).ToListAsync();
        Assert.Equal(new[] { "rain", "snow", "wind" }, items.Select(i => i.Word));
        Assert.Equal(new[] { 1, 2, 3 }, items.Select(i => i.Order));
        Assert.Equal("https://example.com/rain.png", items[0].ExternalImageUrl);
    }

    [Fact]
    public async Task UpdateVocabularyAsync_removes_items_absent_from_request()
    {
        var (db, repository, _) = await CreateAsync();
        await using var _db = db;

        var created = await repository.CreateVocabularyAsync(UserId, new CreateVocabularyExerciseRequest(
            "Animals",
            new List<CreateVocabularyItemRequest>
            {
                new("cat", new[] { "кошка" }, null, null),
                new("dog", new[] { "собака" }, null, null)
            }));

        var updated = await repository.UpdateVocabularyAsync(UserId, created.Value!.Id,
            new CreateVocabularyExerciseRequest(
                "Animals",
                new List<CreateVocabularyItemRequest> { new("cat", new[] { "кошка" }, null, null) }));

        Assert.True(updated.IsSuccess);
        var item = Assert.Single(await _db.VocabularyItems.ToListAsync());
        Assert.Equal("cat", item.Word);
        Assert.Equal(1, item.Order);
    }

    [Fact]
    public async Task UpdateVocabularyAsync_returns_forbidden_when_account_is_not_linked()
    {
        var (db, repository, _) = await CreateAsync();
        await using var _db = db;

        var created = await repository.CreateVocabularyAsync(UserId, new CreateVocabularyExerciseRequest(
            "Animals",
            new List<CreateVocabularyItemRequest> { new("cat", new[] { "кошка" }, null, null) }));

        var updated = await repository.UpdateVocabularyAsync(999, created.Value!.Id,
            new CreateVocabularyExerciseRequest(
                "Weather",
                new List<CreateVocabularyItemRequest> { new("rain", new[] { "дождь" }, null, null) }));

        Assert.Equal(ServiceErrorKind.Forbidden, updated.Error);
    }

    [Fact]
    public async Task UpdateVocabularyAsync_returns_not_found_for_foreign_and_wrong_type()
    {
        var (db, repository, _) = await CreateAsync();
        await using var _db = db;

        var created = await repository.CreateVocabularyAsync(UserId, new CreateVocabularyExerciseRequest(
            "Animals",
            new List<CreateVocabularyItemRequest> { new("cat", new[] { "кошка" }, null, null) }));
        _db.Tutors.Add(new TutorEntity { Name = "Bob", Subject = "German", UserId = 999 });
        await _db.SaveChangesAsync();

        var gapFill = await repository.CreateGapFillAsync(UserId, new CreateGapFillExerciseRequest(
            "Routine",
            new List<CreateGapFillItemRequest>
            {
                new("I ___ here.", new List<CreateGapFillBlankRequest>
                {
                    new(new List<string> { "live" })
                })
            }));

        var request = new CreateVocabularyExerciseRequest(
            "Weather",
            new List<CreateVocabularyItemRequest> { new("rain", new[] { "дождь" }, null, null) });

        var foreign = await repository.UpdateVocabularyAsync(999, created.Value!.Id, request);
        var wrongType = await repository.UpdateVocabularyAsync(UserId, gapFill!.Id, request);

        Assert.Equal(ServiceErrorKind.NotFound, foreign.Error);
        Assert.Equal(ServiceErrorKind.NotFound, wrongType.Error);
    }

    [Fact]
    public async Task UpdateVocabularyAsync_returns_conflict_when_assignment_is_locked()
    {
        var (db, repository, tutor) = await CreateAsync();
        await using var _db = db;

        var created = await repository.CreateVocabularyAsync(UserId, new CreateVocabularyExerciseRequest(
            "Animals",
            new List<CreateVocabularyItemRequest> { new("cat", new[] { "кошка" }, null, null) }));
        _db.Assignments.Add(new AssignmentEntity
        {
            ExerciseId = created.Value!.Id,
            TutorId = tutor.Id,
            AssignedAt = DateTime.UtcNow,
            IsLocked = true
        });
        await _db.SaveChangesAsync();

        var updated = await repository.UpdateVocabularyAsync(UserId, created.Value.Id,
            new CreateVocabularyExerciseRequest(
                "Weather",
                new List<CreateVocabularyItemRequest> { new("rain", new[] { "дождь" }, null, null) }));

        Assert.Equal(ServiceErrorKind.Conflict, updated.Error);
        Assert.Equal("cat", Assert.Single(await _db.VocabularyItems.ToListAsync()).Word);
    }

    [Fact]
    public async Task UpdateVocabularyAsync_copies_dictionary_entry_and_rejects_unavailable_entry()
    {
        var (db, repository, _) = await CreateAsync();
        await using var _db = db;

        var shared = new DictionaryEntryEntity
        {
            TutorId = null,
            SourceLanguage = "en",
            TargetLanguage = "ru",
            Word = "cat",
            Translations = new List<DictionaryEntryTranslationEntity> { new() { Text = "кошка", Ordinal = 1 } },
            ExternalImageUrl = "https://example.com/cat.png",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _db.DictionaryEntries.Add(shared);
        await _db.SaveChangesAsync();

        var created = await repository.CreateVocabularyAsync(UserId, new CreateVocabularyExerciseRequest(
            "Animals",
            new List<CreateVocabularyItemRequest> { new("dog", new[] { "собака" }, null, null) }));

        var updated = await repository.UpdateVocabularyAsync(UserId, created.Value!.Id,
            new CreateVocabularyExerciseRequest(
                "Animals",
                new List<CreateVocabularyItemRequest> { new(null, null, null, null, shared.Id) }));

        Assert.True(updated.IsSuccess);
        var item = Assert.Single(await _db.VocabularyItems.ToListAsync());
        Assert.Equal("cat", item.Word);
        Assert.Equal("кошка", _db.VocabularyItemTranslations.Where(t => t.VocabularyItemId == item.Id).Select(t => t.Text).Single());
        Assert.Equal("https://example.com/cat.png", item.ExternalImageUrl);

        var unavailable = await repository.UpdateVocabularyAsync(UserId, created.Value.Id,
            new CreateVocabularyExerciseRequest(
                "Animals",
                new List<CreateVocabularyItemRequest> { new(null, null, null, null, 12345) }));

        Assert.Equal(ServiceErrorKind.NotFound, unavailable.Error);
        Assert.Equal("cat", Assert.Single(await _db.VocabularyItems.ToListAsync()).Word);
    }

    [Fact]
    public async Task UpdateGapFillAsync_replaces_items_and_blanks()
    {
        var (db, repository, _) = await CreateAsync();
        await using var _db = db;

        var created = await repository.CreateGapFillAsync(UserId, new CreateGapFillExerciseRequest(
            "Routine",
            new List<CreateGapFillItemRequest>
            {
                new("I ___ here.", new List<CreateGapFillBlankRequest>
                {
                    new(new List<string> { "live" })
                })
            }));

        var updated = await repository.UpdateGapFillAsync(UserId, created!.Id,
            new CreateGapFillExerciseRequest(
                "Daily",
                new List<CreateGapFillItemRequest>
                {
                    new("We ___ there.", new List<CreateGapFillBlankRequest>
                    {
                        new(new List<string> { "go", "walk" })
                    }),
                    new("She ___ home.", new List<CreateGapFillBlankRequest>
                    {
                        new(new List<string> { "is" })
                    })
                }));

        Assert.True(updated.IsSuccess);
        Assert.Equal("Daily", updated.Value!.Title);
        Assert.True(updated.Value.UpdatedAt > created.UpdatedAt);

        var items = await _db.GapFillItems.OrderBy(i => i.Order).ToListAsync();
        Assert.Equal(new[] { "We ___ there.", "She ___ home." }, items.Select(i => i.Text));
        Assert.Equal(new[] { 1, 2 }, items.Select(i => i.Order));

        var blanks = await _db.GapFillBlanks.OrderBy(b => b.Item.Order).ThenBy(b => b.Position).ToListAsync();
        Assert.Equal(2, blanks.Count);
        Assert.Equal(1, blanks[0].Position);
        Assert.Equal("[\"go\",\"walk\"]", blanks[0].AcceptedAnswers);
        Assert.Equal(1, blanks[1].Position);
        Assert.Equal("[\"is\"]", blanks[1].AcceptedAnswers);
    }

    [Fact]
    public async Task UpdateGapFillAsync_removes_items_absent_from_request()
    {
        var (db, repository, _) = await CreateAsync();
        await using var _db = db;

        var created = await repository.CreateGapFillAsync(UserId, new CreateGapFillExerciseRequest(
            "Routine",
            new List<CreateGapFillItemRequest>
            {
                new("I ___ here.", new List<CreateGapFillBlankRequest>
                {
                    new(new List<string> { "live" })
                }),
                new("We ___ there.", new List<CreateGapFillBlankRequest>
                {
                    new(new List<string> { "go" })
                })
            }));

        var updated = await repository.UpdateGapFillAsync(UserId, created!.Id,
            new CreateGapFillExerciseRequest(
                "Routine",
                new List<CreateGapFillItemRequest>
                {
                    new("I ___ here.", new List<CreateGapFillBlankRequest>
                    {
                        new(new List<string> { "live" })
                    })
                }));

        Assert.True(updated.IsSuccess);
        Assert.Single(await _db.GapFillItems.ToListAsync());
        Assert.Single(await _db.GapFillBlanks.ToListAsync());
    }

    [Fact]
    public async Task UpdateGapFillAsync_returns_forbidden_when_account_is_not_linked()
    {
        var (db, repository, _) = await CreateAsync();
        await using var _db = db;

        var created = await repository.CreateGapFillAsync(UserId, new CreateGapFillExerciseRequest(
            "Routine",
            new List<CreateGapFillItemRequest>
            {
                new("I ___ here.", new List<CreateGapFillBlankRequest>
                {
                    new(new List<string> { "live" })
                })
            }));

        var updated = await repository.UpdateGapFillAsync(999, created!.Id,
            new CreateGapFillExerciseRequest(
                "Daily",
                new List<CreateGapFillItemRequest>
                {
                    new("We ___ there.", new List<CreateGapFillBlankRequest>
                    {
                        new(new List<string> { "go" })
                    })
                }));

        Assert.Equal(ServiceErrorKind.Forbidden, updated.Error);
    }

    [Fact]
    public async Task UpdateGapFillAsync_returns_not_found_for_foreign_and_wrong_type()
    {
        var (db, repository, _) = await CreateAsync();
        await using var _db = db;

        var created = await repository.CreateGapFillAsync(UserId, new CreateGapFillExerciseRequest(
            "Routine",
            new List<CreateGapFillItemRequest>
            {
                new("I ___ here.", new List<CreateGapFillBlankRequest>
                {
                    new(new List<string> { "live" })
                })
            }));
        var vocabulary = await repository.CreateVocabularyAsync(UserId, new CreateVocabularyExerciseRequest(
            "Animals",
            new List<CreateVocabularyItemRequest> { new("cat", new[] { "кошка" }, null, null) }));
        _db.Tutors.Add(new TutorEntity { Name = "Bob", Subject = "German", UserId = 999 });
        await _db.SaveChangesAsync();

        var request = new CreateGapFillExerciseRequest(
            "Daily",
            new List<CreateGapFillItemRequest>
            {
                new("We ___ there.", new List<CreateGapFillBlankRequest>
                {
                    new(new List<string> { "go" })
                })
            });

        var foreign = await repository.UpdateGapFillAsync(999, created!.Id, request);
        var wrongType = await repository.UpdateGapFillAsync(UserId, vocabulary.Value!.Id, request);

        Assert.Equal(ServiceErrorKind.NotFound, foreign.Error);
        Assert.Equal(ServiceErrorKind.NotFound, wrongType.Error);
    }

    [Fact]
    public async Task UpdateGapFillAsync_returns_conflict_when_assignment_is_locked()
    {
        var (db, repository, tutor) = await CreateAsync();
        await using var _db = db;

        var created = await repository.CreateGapFillAsync(UserId, new CreateGapFillExerciseRequest(
            "Routine",
            new List<CreateGapFillItemRequest>
            {
                new("I ___ here.", new List<CreateGapFillBlankRequest>
                {
                    new(new List<string> { "live" })
                })
            }));
        _db.Assignments.Add(new AssignmentEntity
        {
            ExerciseId = created!.Id,
            TutorId = tutor.Id,
            AssignedAt = DateTime.UtcNow,
            IsLocked = true
        });
        await _db.SaveChangesAsync();

        var updated = await repository.UpdateGapFillAsync(UserId, created.Id,
            new CreateGapFillExerciseRequest(
                "Daily",
                new List<CreateGapFillItemRequest>
                {
                    new("We ___ there.", new List<CreateGapFillBlankRequest>
                    {
                        new(new List<string> { "go" })
                    })
                }));

        Assert.Equal(ServiceErrorKind.Conflict, updated.Error);
        Assert.Equal("I ___ here.", Assert.Single(await _db.GapFillItems.ToListAsync()).Text);
    }

    [Fact]
    public async Task UpdateSentenceBuildAsync_replaces_items_and_words()
    {
        var (db, repository, _) = await CreateAsync();
        await using var _db = db;

        var created = await repository.CreateSentenceBuildAsync(UserId, new CreateSentenceBuildExerciseRequest(
            "Wants",
            new List<CreateSentenceBuildItemRequest>
            {
                new("I want to drink", "Я хочу пить", new List<string> { "cold" })
            }));

        var updated = await repository.UpdateSentenceBuildAsync(UserId, created!.Id,
            new CreateSentenceBuildExerciseRequest(
                "Walks",
                new List<CreateSentenceBuildItemRequest>
                {
                    new("I go home", "Я иду домой", new List<string> { "quickly" }),
                    new("She reads a book", "Она читает")
                }));

        Assert.True(updated.IsSuccess);
        Assert.Equal("Walks", updated.Value!.Title);
        Assert.True(updated.Value.UpdatedAt > created.UpdatedAt);

        var items = await _db.SentenceBuildItems.OrderBy(i => i.Order).ToListAsync();
        Assert.Equal(new[] { "I go home", "She reads a book" }, items.Select(i => i.Original));
        Assert.Equal(new[] { "Я иду домой", "Она читает" }, items.Select(i => i.Translation));
        Assert.Equal(new[] { 1, 2 }, items.Select(i => i.Order));

        var words = await _db.SentenceBuildWords
            .OrderBy(w => w.Item.Order).ThenBy(w => w.BankOrder).ToListAsync();
        Assert.Equal(8, words.Count);
        Assert.Equal(new[] { 1, 2, 3, 4, 1, 2, 3, 4 }, words.Select(w => w.BankOrder));
        Assert.Equal(new int?[] { 1, 2, 3, null, 1, 2, 3, 4 }, words.Select(w => w.AnswerPosition));
        Assert.DoesNotContain(words, w => w.Word == "cold");
    }

    [Fact]
    public async Task UpdateSentenceBuildAsync_removes_items_absent_from_request()
    {
        var (db, repository, _) = await CreateAsync();
        await using var _db = db;

        var created = await repository.CreateSentenceBuildAsync(UserId, new CreateSentenceBuildExerciseRequest(
            "Wants",
            new List<CreateSentenceBuildItemRequest>
            {
                new("I want to drink", "Я хочу пить", new List<string> { "cold" }),
                new("I want to eat", "Я хочу есть")
            }));

        var updated = await repository.UpdateSentenceBuildAsync(UserId, created!.Id,
            new CreateSentenceBuildExerciseRequest(
                "Wants",
                new List<CreateSentenceBuildItemRequest>
                {
                    new("I want to drink", "Я хочу пить", new List<string> { "cold" })
                }));

        Assert.True(updated.IsSuccess);
        Assert.Single(await _db.SentenceBuildItems.ToListAsync());
        Assert.Equal(5, (await _db.SentenceBuildWords.ToListAsync()).Count);
    }

    [Fact]
    public async Task UpdateSentenceBuildAsync_returns_forbidden_when_account_is_not_linked()
    {
        var (db, repository, _) = await CreateAsync();
        await using var _db = db;

        var created = await repository.CreateSentenceBuildAsync(UserId, new CreateSentenceBuildExerciseRequest(
            "Wants",
            new List<CreateSentenceBuildItemRequest>
            {
                new("I", "Я хочу пить")
            }));

        var updated = await repository.UpdateSentenceBuildAsync(999, created!.Id,
            new CreateSentenceBuildExerciseRequest(
                "Walks",
                new List<CreateSentenceBuildItemRequest>
                {
                    new("I go home", "Я иду домой")
                }));

        Assert.Equal(ServiceErrorKind.Forbidden, updated.Error);
    }

    [Fact]
    public async Task UpdateSentenceBuildAsync_returns_not_found_for_foreign_and_wrong_type()
    {
        var (db, repository, _) = await CreateAsync();
        await using var _db = db;

        var created = await repository.CreateSentenceBuildAsync(UserId, new CreateSentenceBuildExerciseRequest(
            "Wants",
            new List<CreateSentenceBuildItemRequest>
            {
                new("I", "Я хочу пить")
            }));
        var vocabulary = await repository.CreateVocabularyAsync(UserId, new CreateVocabularyExerciseRequest(
            "Animals",
            new List<CreateVocabularyItemRequest> { new("cat", new[] { "кошка" }, null, null) }));
        _db.Tutors.Add(new TutorEntity { Name = "Bob", Subject = "German", UserId = 999 });
        await _db.SaveChangesAsync();

        var request = new CreateSentenceBuildExerciseRequest(
            "Walks",
            new List<CreateSentenceBuildItemRequest>
            {
                new("I go home", "Я иду домой")
            });

        var foreign = await repository.UpdateSentenceBuildAsync(999, created!.Id, request);
        var wrongType = await repository.UpdateSentenceBuildAsync(UserId, vocabulary.Value!.Id, request);

        Assert.Equal(ServiceErrorKind.NotFound, foreign.Error);
        Assert.Equal(ServiceErrorKind.NotFound, wrongType.Error);
    }

    [Fact]
    public async Task UpdateSentenceBuildAsync_returns_conflict_when_assignment_is_locked()
    {
        var (db, repository, tutor) = await CreateAsync();
        await using var _db = db;

        var created = await repository.CreateSentenceBuildAsync(UserId, new CreateSentenceBuildExerciseRequest(
            "Wants",
            new List<CreateSentenceBuildItemRequest>
            {
                new("I", "Я хочу пить")
            }));
        _db.Assignments.Add(new AssignmentEntity
        {
            ExerciseId = created!.Id,
            TutorId = tutor.Id,
            AssignedAt = DateTime.UtcNow,
            IsLocked = true
        });
        await _db.SaveChangesAsync();

        var updated = await repository.UpdateSentenceBuildAsync(UserId, created.Id,
            new CreateSentenceBuildExerciseRequest(
                "Walks",
                new List<CreateSentenceBuildItemRequest>
                {
                    new("I go home", "Я иду домой")
                }));

        Assert.Equal(ServiceErrorKind.Conflict, updated.Error);
        Assert.Equal("Я хочу пить", Assert.Single(await _db.SentenceBuildItems.ToListAsync()).Translation);
    }

    [Fact]
    public async Task ArchiveAsync_sets_flag_and_rejects_second_call()
    {
        var (db, repository, _) = await CreateAsync();
        await using var _db = db;

        var created = await repository.CreateVocabularyAsync(UserId, new CreateVocabularyExerciseRequest(
            "Animals",
            new List<CreateVocabularyItemRequest> { new("cat", new[] { "кошка" }, null, null) }));

        var archived = await repository.ArchiveAsync(UserId, created.Value!.Id);
        var again = await repository.ArchiveAsync(UserId, created.Value.Id);
        var entity = await _db.Exercises.SingleAsync(e => e.Id == created.Value.Id);

        Assert.True(archived.IsSuccess);
        Assert.Equal(ServiceErrorKind.Conflict, again.Error);
        Assert.True(entity.IsArchived);
        Assert.True(entity.UpdatedAt > created.Value.UpdatedAt);
    }

    [Fact]
    public async Task UnarchiveAsync_clears_flag_and_rejects_active_exercise()
    {
        var (db, repository, _) = await CreateAsync();
        await using var _db = db;

        var created = await repository.CreateVocabularyAsync(UserId, new CreateVocabularyExerciseRequest(
            "Animals",
            new List<CreateVocabularyItemRequest> { new("cat", new[] { "кошка" }, null, null) }));
        var id = created.Value!.Id;

        var active = await repository.UnarchiveAsync(UserId, id);
        var archived = await repository.ArchiveAsync(UserId, id);
        var restored = await repository.UnarchiveAsync(UserId, id);
        var again = await repository.UnarchiveAsync(UserId, id);
        var entity = await _db.Exercises.SingleAsync(e => e.Id == id);

        Assert.Equal(ServiceErrorKind.Conflict, active.Error);
        Assert.True(archived.IsSuccess);
        Assert.True(restored.IsSuccess);
        Assert.Equal(ServiceErrorKind.Conflict, again.Error);
        Assert.False(entity.IsArchived);
    }

    [Fact]
    public async Task ArchiveAsync_returns_forbidden_and_not_found()
    {
        var (db, repository, _) = await CreateAsync();
        await using var _db = db;

        var created = await repository.CreateVocabularyAsync(UserId, new CreateVocabularyExerciseRequest(
            "Animals",
            new List<CreateVocabularyItemRequest> { new("cat", new[] { "кошка" }, null, null) }));
        _db.Tutors.Add(new TutorEntity { Name = "Bob", Subject = "German", UserId = 999 });
        await _db.SaveChangesAsync();

        var unlinked = await repository.ArchiveAsync(12345, created.Value!.Id);
        var foreign = await repository.ArchiveAsync(999, created.Value.Id);
        var missing = await repository.ArchiveAsync(UserId, 12345);

        Assert.Equal(ServiceErrorKind.Forbidden, unlinked.Error);
        Assert.Equal(ServiceErrorKind.NotFound, foreign.Error);
        Assert.Equal(ServiceErrorKind.NotFound, missing.Error);
    }

    [Fact]
    public async Task ArchiveAsync_allows_exercise_with_locked_assignment()
    {
        var (db, repository, tutor) = await CreateAsync();
        await using var _db = db;

        var created = await repository.CreateVocabularyAsync(UserId, new CreateVocabularyExerciseRequest(
            "Animals",
            new List<CreateVocabularyItemRequest> { new("cat", new[] { "кошка" }, null, null) }));
        _db.Assignments.Add(new AssignmentEntity
        {
            ExerciseId = created.Value!.Id,
            TutorId = tutor.Id,
            AssignedAt = DateTime.UtcNow,
            IsLocked = true
        });
        await _db.SaveChangesAsync();

        var archived = await repository.ArchiveAsync(UserId, created.Value.Id);
        var entity = await _db.Exercises.SingleAsync(e => e.Id == created.Value.Id);

        Assert.True(archived.IsSuccess);
        Assert.True(entity.IsArchived);
    }

    [Fact]
    public async Task PublishAsync_requires_owner_and_archive_blocks_publication()
    {
        var (db, repository, _) = await CreateAsync();
        await using var _db = db;

        var created = await repository.CreateVocabularyAsync(UserId, new CreateVocabularyExerciseRequest(
            "Animals",
            new List<CreateVocabularyItemRequest> { new("cat", new[] { "кошка" }, null, null) }));
        var id = created.Value!.Id;
        _db.Tutors.Add(new TutorEntity { Name = "Bob", Subject = "German", UserId = 999 });
        await _db.SaveChangesAsync();

        var foreign = await repository.PublishAsync(999, id);
        var unlinked = await repository.PublishAsync(12345, id);
        var missing = await repository.PublishAsync(UserId, 12345);
        var published = await repository.PublishAsync(UserId, id);
        var again = await repository.PublishAsync(UserId, id);
        var entity = await _db.Exercises.SingleAsync(e => e.Id == id);

        Assert.Equal(ServiceErrorKind.NotFound, foreign.Error);
        Assert.Equal(ServiceErrorKind.Forbidden, unlinked.Error);
        Assert.Equal(ServiceErrorKind.NotFound, missing.Error);
        Assert.True(published.IsSuccess);
        Assert.Equal(ServiceErrorKind.Conflict, again.Error);
        Assert.True(entity.IsPublic);

        var archived = await repository.ArchiveAsync(UserId, id);
        entity = await _db.Exercises.SingleAsync(e => e.Id == id);
        Assert.True(archived.IsSuccess);
        Assert.False(entity.IsPublic);

        var publishArchived = await repository.PublishAsync(UserId, id);
        Assert.Equal(ServiceErrorKind.Conflict, publishArchived.Error);

        var restored = await repository.UnarchiveAsync(UserId, id);
        var unpublishInactive = await repository.UnpublishAsync(UserId, id);
        Assert.True(restored.IsSuccess);
        Assert.Equal(ServiceErrorKind.Conflict, unpublishInactive.Error);
    }

    [Fact]
    public async Task Public_catalog_returns_only_active_public_exercises_and_detail_hides_private()
    {
        var (db, repository, _) = await CreateAsync();
        await using var _db = db;

        var pub = await repository.CreateVocabularyAsync(UserId, new CreateVocabularyExerciseRequest(
            "Farm Animals",
            new List<CreateVocabularyItemRequest> { new("cat", new[] { "кошка" }, null, null) }));
        var priv = await repository.CreateVocabularyAsync(UserId, new CreateVocabularyExerciseRequest(
            "Private Words",
            new List<CreateVocabularyItemRequest> { new("dog", new[] { "собака" }, null, null) }));
        var arch = await repository.CreateVocabularyAsync(UserId, new CreateVocabularyExerciseRequest(
            "Old Farm",
            new List<CreateVocabularyItemRequest> { new("cow", new[] { "корова" }, null, null) }));

        Assert.True((await repository.PublishAsync(UserId, pub.Value!.Id)).IsSuccess);
        Assert.True((await repository.PublishAsync(UserId, arch.Value!.Id)).IsSuccess);
        Assert.True((await repository.ArchiveAsync(UserId, arch.Value.Id)).IsSuccess);

        var all = await repository.GetPublicAsync(null, null);
        var only = Assert.Single(all);
        Assert.Equal(pub.Value.Id, only.Id);
        Assert.True(only.IsPublic);
        Assert.Empty(await repository.GetPublicAsync("GapFill", null));
        Assert.Equal(pub.Value.Id, Assert.Single(await repository.GetPublicAsync(null, "farm")).Id);
        Assert.NotNull(await repository.GetPublicDetailAsync(pub.Value.Id));
        Assert.Null(await repository.GetPublicDetailAsync(priv.Value!.Id));
        Assert.Null(await repository.GetPublicDetailAsync(arch.Value.Id));
    }
}
