using Microsoft.EntityFrameworkCore;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Services;
using TutorPupil.Infrastructure.Data;
using TutorPupil.Infrastructure.Entities;

namespace TutorPupil.Infrastructure.Tests;

public class PupilExerciseRepositoryTests
{
    private const int UserId = 7;
    private const int ForeignUserId = 8;

    private static async Task<(AppDbContext Db, PupilExerciseRepository Repository,
        PupilEntity Pupil, TutorEntity Tutor)> CreateAsync()
    {
        var db = TestDbContextFactory.Create();
        var pupil = new PupilEntity
        {
            Name = "Ann", Grade = 5, ContactInfo = string.Empty, UserId = UserId
        };
        var tutor = new TutorEntity { Name = "Anna", Subject = "English", UserId = 99 };
        db.Pupils.Add(pupil);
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

        return (db, new PupilExerciseRepository(db), pupil, tutor);
    }

    private static async Task<(AssignmentEntity Assignment, List<int> ItemIds)>
        CreateVocabularyAssignmentAsync(
            AppDbContext db, TutorEntity tutor, int? pupilId, int? groupId,
            DateTime? dueAt = null, bool selfAssigned = false)
    {
        var exercise = NewExercise(tutor.Id, ExerciseTypes.Vocabulary, "Animals");
        db.Exercises.Add(exercise);
        await db.SaveChangesAsync();

        var cat = new VocabularyItemEntity
        {
            ExerciseId = exercise.Id, Order = 1, Word = "cat", Translations = new List<VocabularyItemTranslationEntity> { new() { Text = "кошка", Ordinal = 1 } }
        };
        var dog = new VocabularyItemEntity
        {
            ExerciseId = exercise.Id, Order = 2, Word = "dog", Translations = new List<VocabularyItemTranslationEntity> { new() { Text = "собака", Ordinal = 1 } }
        };
        db.VocabularyItems.AddRange(cat, dog);

        var assignment = new AssignmentEntity
        {
            ExerciseId = exercise.Id,
            TutorId = tutor.Id,
            PupilId = pupilId,
            GroupId = groupId,
            AssignedAt = DateTime.UtcNow,
            DueAt = dueAt,
            IsSelfAssigned = selfAssigned
        };
        db.Assignments.Add(assignment);
        await db.SaveChangesAsync();

        return (assignment, new List<int> { cat.Id, dog.Id });
    }

    private static ExerciseEntity NewExercise(int tutorId, string type, string title)
    {
        var now = DateTime.UtcNow;
        return new ExerciseEntity
        {
            TutorId = tutorId,
            Type = type,
            SchemaVersion = 1,
            Title = title,
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    [Fact]
    public async Task GetAssignmentsAsync_returns_direct_and_group_assignments_with_stats()
    {
        var (db, repository, pupil, tutor) = await CreateAsync();
        await using var _db = db;

        var direct = await CreateVocabularyAssignmentAsync(_db, tutor, pupil.Id, null);
        var group = new GroupEntity { TutorId = tutor.Id, Name = "Group", CreatedAt = DateTime.UtcNow };
        _db.Groups.Add(group);
        await _db.SaveChangesAsync();
        _db.GroupMembers.Add(new GroupMemberEntity
        {
            GroupId = group.Id, PupilId = pupil.Id, JoinedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();
        var grouped = await CreateVocabularyAssignmentAsync(_db, tutor, null, group.Id);

        var submitted = await repository.SubmitVocabularyAsync(UserId, direct.Assignment.Id,
            new SubmitVocabularyRequest(new List<SubmitVocabularyAnswerRequest>
            {
                new(direct.ItemIds[0], "кошка"),
                new(direct.ItemIds[1], "собака")
            }));
        Assert.True(submitted.IsSuccess);

        var result = await repository.GetAssignmentsAsync(UserId);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value!.Count);
        var directItem = Assert.Single(result.Value, a => a.AssignmentId == direct.Assignment.Id);
        Assert.Equal(1, directItem.AttemptCount);
        Assert.Equal(2, directItem.BestScore);
        Assert.Equal(2, directItem.MaxScore);
        Assert.NotNull(directItem.LastSubmittedAt);
        Assert.True(directItem.IsLocked);
        Assert.False(directItem.IsSelfAssigned);
        Assert.Contains(result.Value, a => a.AssignmentId == grouped.Assignment.Id);
    }

    [Fact]
    public async Task GetAssignmentsAsync_reports_self_assigned_flag_for_public_catalog_assignments()
    {
        var (db, repository, pupil, tutor) = await CreateAsync();
        await using var _db = db;

        var teacher = await CreateVocabularyAssignmentAsync(_db, tutor, pupil.Id, null);
        var self = await CreateVocabularyAssignmentAsync(_db, tutor, pupil.Id, null, selfAssigned: true);

        var result = await repository.GetAssignmentsAsync(UserId);

        Assert.True(result.IsSuccess);
        var teacherItem = Assert.Single(result.Value!, a => a.AssignmentId == teacher.Assignment.Id);
        var selfItem = Assert.Single(result.Value!, a => a.AssignmentId == self.Assignment.Id);
        Assert.False(teacherItem.IsSelfAssigned);
        Assert.True(selfItem.IsSelfAssigned);
    }

    [Fact]
    public async Task GetAssignmentsAsync_returns_forbidden_when_account_is_not_linked()
    {
        var (db, repository, _, _) = await CreateAsync();
        await using var _db = db;

        var result = await repository.GetAssignmentsAsync(999);

        Assert.Equal(ServiceErrorKind.Forbidden, result.Error);
    }

    [Fact]
    public async Task GetAssignmentAsync_returns_content_and_not_found_for_other_pupil()
    {
        var (db, repository, pupil, tutor) = await CreateAsync();
        await using var _db = db;
        _db.Pupils.Add(new PupilEntity
        {
            Name = "Bob", Grade = 5, ContactInfo = string.Empty, UserId = ForeignUserId
        });
        await _db.SaveChangesAsync();

        var assignment = await CreateVocabularyAssignmentAsync(_db, tutor, pupil.Id, null);
        var detail = await repository.GetAssignmentAsync(UserId, assignment.Assignment.Id);
        var foreign = await repository.GetAssignmentAsync(ForeignUserId, assignment.Assignment.Id);

        Assert.True(detail.IsSuccess);
        Assert.Equal(assignment.Assignment.Id, detail.Value!.Assignment.Id);
        Assert.Equal(2, detail.Value.Exercise.VocabularyItems!.Count);
        Assert.Null(detail.Value.Exercise.GapFillItems);
        Assert.Equal(ServiceErrorKind.NotFound, foreign.Error);
    }

    [Fact]
    public async Task SubmitVocabularyAsync_checks_answers_and_numbers_attempts()
    {
        var (db, repository, pupil, tutor) = await CreateAsync();
        await using var _db = db;

        var assignment = await CreateVocabularyAssignmentAsync(_db, tutor, pupil.Id, null);
        var request = new SubmitVocabularyRequest(new List<SubmitVocabularyAnswerRequest>
        {
            new(assignment.ItemIds[0], " КОШКА "),
            new(assignment.ItemIds[1], "волк")
        });

        var first = await repository.SubmitVocabularyAsync(UserId, assignment.Assignment.Id, request);
        var second = await repository.SubmitVocabularyAsync(UserId, assignment.Assignment.Id, request);

        Assert.True(first.IsSuccess);
        Assert.Equal(1, first.Value!.Submission.Score);
        Assert.Equal(2, first.Value.Submission.MaxScore);
        Assert.Equal(1, first.Value.Submission.AttemptNumber);
        Assert.Equal("Submitted", first.Value.Submission.Status);
        Assert.False(first.Value.IsLate);
        Assert.True(first.Value.Answers[0].IsCorrect);
        Assert.False(first.Value.Answers[1].IsCorrect);
        Assert.Equal(2, second.Value!.Submission.AttemptNumber);
        Assert.True((await _db.Assignments.FindAsync(assignment.Assignment.Id))!.IsLocked);
    }

    [Fact]
    public async Task SubmitVocabularyAsync_marks_late_submission_after_due_at()
    {
        var (db, repository, pupil, tutor) = await CreateAsync();
        await using var _db = db;

        var assignment = await CreateVocabularyAssignmentAsync(
            _db, tutor, pupil.Id, null, DateTime.UtcNow.AddDays(-1));

        var result = await repository.SubmitVocabularyAsync(UserId, assignment.Assignment.Id,
            new SubmitVocabularyRequest(new List<SubmitVocabularyAnswerRequest>
            {
                new(assignment.ItemIds[0], "кошка")
            }));

        Assert.True(result.IsSuccess);
        Assert.True(result.Value!.IsLate);
    }

    [Fact]
    public async Task SubmitGapFillAsync_checks_accepted_answers()
    {
        var (db, repository, pupil, tutor) = await CreateAsync();
        await using var _db = db;

        var exercise = NewExercise(tutor.Id, ExerciseTypes.GapFill, "Routine");
        _db.Exercises.Add(exercise);
        await _db.SaveChangesAsync();
        var item = new GapFillItemEntity { ExerciseId = exercise.Id, Order = 1, Text = "I ___ here." };
        _db.GapFillItems.Add(item);
        await _db.SaveChangesAsync();
        var blank = new GapFillBlankEntity
        {
            ItemId = item.Id, Position = 1, AcceptedAnswers = "[\"go\",\"walk\"]"
        };
        _db.GapFillBlanks.Add(blank);
        var assignment = new AssignmentEntity
        {
            ExerciseId = exercise.Id, TutorId = tutor.Id, PupilId = pupil.Id, AssignedAt = DateTime.UtcNow
        };
        _db.Assignments.Add(assignment);
        await _db.SaveChangesAsync();

        var result = await repository.SubmitGapFillAsync(UserId, assignment.Id,
            new SubmitGapFillRequest(new List<SubmitGapFillAnswerRequest>
            {
                new(blank.Id, " WALK ")
            }));

        Assert.True(result.IsSuccess);
        Assert.Equal(1, result.Value!.Submission.Score);
        Assert.Equal(1, result.Value.Submission.MaxScore);
        Assert.True(result.Value.Answers[0].IsCorrect);
        Assert.Equal("WALK", result.Value.Answers[0].Given);
    }

    [Fact]
    public async Task SubmitSentenceBuildAsync_checks_word_order_and_returns_text()
    {
        var (db, repository, pupil, tutor) = await CreateAsync();
        await using var _db = db;

        var exercise = NewExercise(tutor.Id, ExerciseTypes.SentenceBuild, "Wants");
        _db.Exercises.Add(exercise);
        await _db.SaveChangesAsync();
        var item = new SentenceBuildItemEntity { ExerciseId = exercise.Id, Order = 1, Translation = "Я хочу пить" };
        _db.SentenceBuildItems.Add(item);
        await _db.SaveChangesAsync();
        var first = new SentenceBuildWordEntity { ItemId = item.Id, Word = "I", BankOrder = 1, AnswerPosition = 1 };
        var second = new SentenceBuildWordEntity { ItemId = item.Id, Word = "want", BankOrder = 2, AnswerPosition = 2 };
        var distractor = new SentenceBuildWordEntity { ItemId = item.Id, Word = "cold", BankOrder = 3 };
        _db.SentenceBuildWords.AddRange(first, second, distractor);
        var assignment = new AssignmentEntity
        {
            ExerciseId = exercise.Id, TutorId = tutor.Id, PupilId = pupil.Id, AssignedAt = DateTime.UtcNow
        };
        _db.Assignments.Add(assignment);
        await _db.SaveChangesAsync();

        var result = await repository.SubmitSentenceBuildAsync(UserId, assignment.Id,
            new SubmitSentenceBuildRequest(new List<SubmitSentenceBuildAnswerRequest>
            {
                new(item.Id, new List<int> { first.Id, second.Id })
            }));

        Assert.True(result.IsSuccess);
        Assert.Equal(1, result.Value!.Submission.Score);
        Assert.Equal(1, result.Value.Submission.MaxScore);
        Assert.True(result.Value.Answers[0].IsCorrect);
        Assert.Equal("I want", result.Value.Answers[0].Given);
    }

    [Fact]
    public async Task SubmitVocabularyAsync_returns_conflicts_for_bad_targets()
    {
        var (db, repository, pupil, tutor) = await CreateAsync();
        await using var _db = db;

        var vocabulary = await CreateVocabularyAssignmentAsync(_db, tutor, pupil.Id, null);
        var other = await CreateVocabularyAssignmentAsync(_db, tutor, pupil.Id, null);
        var gapFillExercise = NewExercise(tutor.Id, ExerciseTypes.GapFill, "Routine");
        _db.Exercises.Add(gapFillExercise);
        await _db.SaveChangesAsync();
        var gapFillAssignment = new AssignmentEntity
        {
            ExerciseId = gapFillExercise.Id,
            TutorId = tutor.Id,
            PupilId = pupil.Id,
            AssignedAt = DateTime.UtcNow
        };
        _db.Assignments.Add(gapFillAssignment);
        await _db.SaveChangesAsync();

        var wrongType = await repository.SubmitVocabularyAsync(UserId, gapFillAssignment.Id,
            new SubmitVocabularyRequest(new List<SubmitVocabularyAnswerRequest>
            {
                new(vocabulary.ItemIds[0], "кошка")
            }));
        var foreignItem = await repository.SubmitVocabularyAsync(UserId, vocabulary.Assignment.Id,
            new SubmitVocabularyRequest(new List<SubmitVocabularyAnswerRequest>
            {
                new(other.ItemIds[0], "кошка")
            }));
        var duplicate = await repository.SubmitVocabularyAsync(UserId, vocabulary.Assignment.Id,
            new SubmitVocabularyRequest(new List<SubmitVocabularyAnswerRequest>
            {
                new(vocabulary.ItemIds[0], "кошка"),
                new(vocabulary.ItemIds[0], "кошка")
            }));

        Assert.Equal(ServiceErrorKind.Conflict, wrongType.Error);
        Assert.Equal(ServiceErrorKind.Conflict, foreignItem.Error);
        Assert.Equal(ServiceErrorKind.Conflict, duplicate.Error);
    }

    [Fact]
    public async Task GetSubmissionsAsync_and_GetSubmissionAsync_return_checked_answers()
    {
        var (db, repository, pupil, tutor) = await CreateAsync();
        await using var _db = db;

        var assignment = await CreateVocabularyAssignmentAsync(_db, tutor, pupil.Id, null);
        var submit = await repository.SubmitVocabularyAsync(UserId, assignment.Assignment.Id,
            new SubmitVocabularyRequest(new List<SubmitVocabularyAnswerRequest>
            {
                new(assignment.ItemIds[0], "кошка")
            }));
        Assert.True(submit.IsSuccess);

        var list = await repository.GetSubmissionsAsync(UserId, assignment.Assignment.Id);
        var single = await repository.GetSubmissionAsync(UserId, submit.Value!.Submission.Id);

        Assert.True(list.IsSuccess);
        Assert.Single(list.Value!);
        Assert.True(single.IsSuccess);
        Assert.Equal(submit.Value.Submission.Id, single.Value!.Submission.Id);
        Assert.Equal(assignment.ItemIds[0], Assert.Single(single.Value.Answers).TargetId);
        Assert.True(Assert.Single(single.Value.Answers).IsCorrect);
    }

    [Fact]
    public async Task TakePublicAsync_creates_self_assignment_and_returns_same_on_repeat()
    {
        var (db, repository, _, tutor) = await CreateAsync();
        await using var _db = db;
        var solo = new PupilEntity
        {
            Name = "Solo", Grade = 5, ContactInfo = string.Empty, UserId = 555
        };
        _db.Pupils.Add(solo);
        _db.Pupils.Add(new PupilEntity
        {
            Name = "Other", Grade = 5, ContactInfo = string.Empty, UserId = ForeignUserId
        });
        var exercise = NewExercise(tutor.Id, ExerciseTypes.Vocabulary, "Animals");
        exercise.IsPublic = true;
        _db.Exercises.Add(exercise);
        await _db.SaveChangesAsync();
        var cat = new VocabularyItemEntity
        {
            ExerciseId = exercise.Id, Order = 1, Word = "cat", Translations = new List<VocabularyItemTranslationEntity> { new() { Text = "кошка", Ordinal = 1 } }
        };
        _db.VocabularyItems.Add(cat);
        await _db.SaveChangesAsync();

        var taken = await repository.TakePublicAsync(555, exercise.Id);
        var again = await repository.TakePublicAsync(555, exercise.Id);
        var stored = await _db.Assignments.SingleAsync(a => a.Id == taken.Value!.Assignment.Id);

        Assert.True(taken.IsSuccess);
        Assert.True(taken.Value!.Created);
        Assert.Equal(solo.Id, stored.PupilId);
        Assert.Equal(tutor.Id, stored.TutorId);
        Assert.True(stored.IsSelfAssigned);
        Assert.False(again.Value!.Created);
        Assert.Equal(stored.Id, again.Value.Assignment.Id);

        var detail = await repository.GetAssignmentAsync(555, stored.Id);
        Assert.True(detail.IsSuccess);
        Assert.Equal(new[] { "кошка" }, Assert.Single(detail.Value!.Exercise.VocabularyItems!).Translations);
        var submitted = await repository.SubmitVocabularyAsync(555, stored.Id,
            new SubmitVocabularyRequest(new List<SubmitVocabularyAnswerRequest> { new(cat.Id, "кошка") }));
        Assert.True(submitted.IsSuccess);
        Assert.Equal(1, submitted.Value!.Submission.Score);

        var listed = await repository.GetAssignmentsAsync(555);
        Assert.Equal(stored.Id, Assert.Single(listed.Value!).AssignmentId);

        Assert.True((await _db.Exercises.FirstAsync(e => e.Id == exercise.Id)).IsPublic);
        _db.Exercises.First(e => e.Id == exercise.Id).IsPublic = false;
        await _db.SaveChangesAsync();
        var afterUnpublish = await repository.GetAssignmentAsync(555, stored.Id);
        Assert.True(afterUnpublish.IsSuccess);

        var foreign = await repository.GetAssignmentAsync(ForeignUserId, stored.Id);
        Assert.Equal(ServiceErrorKind.NotFound, foreign.Error);
    }

    [Fact]
    public async Task TakePublicAsync_rejects_private_archived_and_unlinked_account()
    {
        var (db, repository, _, tutor) = await CreateAsync();
        await using var _db = db;

        var priv = NewExercise(tutor.Id, ExerciseTypes.Vocabulary, "Private");
        var archived = NewExercise(tutor.Id, ExerciseTypes.Vocabulary, "Archived");
        archived.IsPublic = true;
        archived.IsArchived = true;
        _db.Exercises.AddRange(priv, archived);
        await _db.SaveChangesAsync();

        var privateResult = await repository.TakePublicAsync(UserId, priv.Id);
        var archivedResult = await repository.TakePublicAsync(UserId, archived.Id);
        var unlinked = await repository.TakePublicAsync(999, priv.Id);

        Assert.Equal(ServiceErrorKind.NotFound, privateResult.Error);
        Assert.Equal(ServiceErrorKind.NotFound, archivedResult.Error);
        Assert.Equal(ServiceErrorKind.Forbidden, unlinked.Error);
    }
}
