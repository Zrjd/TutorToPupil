using Microsoft.EntityFrameworkCore;
using TutorPupil.Application.Requests;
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
        var (db, repository, _) = await CreateAsync();
        await using var _db = db;

        var created = await repository.CreateVocabularyAsync(UserId, new CreateVocabularyExerciseRequest(
            "Animals",
            new List<CreateVocabularyItemRequest>
            {
                new("cat", "кошка", null, "https://example.com/cat.png"),
                new("dog", "собака", 3, null)
            }));

        Assert.NotNull(created);
        Assert.Equal("Vocabulary", created!.Type);
        Assert.Equal(1, created.SchemaVersion);

        var items = await _db.VocabularyItems.OrderBy(i => i.Order).ToListAsync();
        Assert.Equal(new[] { "cat", "dog" }, items.Select(i => i.Word));
        Assert.Equal(new[] { 1, 2 }, items.Select(i => i.Order));
        Assert.Equal("https://example.com/cat.png", items[0].ExternalImageUrl);
        Assert.Equal(3, items[1].ImageMediaFileId);
    }

    [Fact]
    public async Task CreateVocabularyAsync_returns_null_when_account_is_not_linked()
    {
        var (db, repository, _) = await CreateAsync();
        await using var _db = db;

        var created = await repository.CreateVocabularyAsync(999, new CreateVocabularyExerciseRequest(
            "Animals",
            new List<CreateVocabularyItemRequest> { new("cat", "кошка", null, null) }));

        Assert.Null(created);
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
                })
            }));

        Assert.NotNull(created);

        var blanks = await _db.GapFillBlanks.OrderBy(b => b.Position).ToListAsync();
        Assert.Equal(new[] { 1, 2 }, blanks.Select(b => b.Position));
        Assert.Equal("[\"go\",\"walk\"]", blanks[0].AcceptedAnswers);
    }

    [Fact]
    public async Task CreateSentenceBuildAsync_keeps_answer_order_and_distractors()
    {
        var (db, repository, _) = await CreateAsync();
        await using var _db = db;

        var created = await repository.CreateSentenceBuildAsync(UserId, new CreateSentenceBuildExerciseRequest(
            "Wants",
            new List<CreateSentenceBuildItemRequest>
            {
                new("Я хочу пить", new List<CreateSentenceBuildWordRequest>
                {
                    new("I", 1),
                    new("cold", null),
                    new("want", 2)
                })
            }));

        Assert.NotNull(created);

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
            new List<CreateVocabularyItemRequest> { new("cat", "кошка", null, null) }));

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
                new("cat", "кошка", null, null),
                new("dog", "собака", null, null)
            }));

        var detail = await repository.GetDetailAsync(UserId, created!.Id);
        var foreign = await repository.GetDetailAsync(999, created.Id);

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
}
