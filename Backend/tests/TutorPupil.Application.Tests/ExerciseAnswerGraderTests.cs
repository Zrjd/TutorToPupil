using TutorPupil.Application.DTO;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Services;

namespace TutorPupil.Application.Tests;

public class ExerciseAnswerGraderTests
{
    private static ExerciseDetailDto VocabularyExercise() => new(
        new ExerciseDto(1, 1, ExerciseTypes.Vocabulary, 1, "Animals",
            DateTime.UtcNow, DateTime.UtcNow, false),
        new List<VocabularyItemDto>
        {
            new(10, 1, 1, "cat", new[] { "кошка", "кот" }, null, null),
            new(11, 1, 2, "dog", new[] { "собака" }, null, null)
        },
        null,
        null,
        null,
        null);

    private static ExerciseDetailDto GapFillExercise() => new(
        new ExerciseDto(2, 1, ExerciseTypes.GapFill, 1, "Routine",
            DateTime.UtcNow, DateTime.UtcNow, false),
        null,
        new List<GapFillItemDto>
        {
            new(20, 2, 1, "I ___ here.", "[]")
        },
        new List<GapFillBlankDto>
        {
            new(21, 20, 1, "[\"live\",\"stay\"]")
        },
        null,
        null);

    private static ExerciseDetailDto SentenceBuildExercise() => new(
        new ExerciseDto(3, 1, ExerciseTypes.SentenceBuild, 1, "Wants",
            DateTime.UtcNow, DateTime.UtcNow, false),
        null,
        null,
        null,
        new List<SentenceBuildItemDto>
        {
            new(30, 3, 1, "I want", "Я хочу")
        },
        new List<SentenceBuildWordDto>
        {
            new(31, 30, "I", 1, 1),
            new(32, 30, "want", 2, 2),
            new(33, 30, "cold", 3, null)
        });

    [Fact]
    public void Vocabulary_scores_case_insensitive_answers_and_full_max()
    {
        var result = ExerciseAnswerGrader.GradeVocabulary(VocabularyExercise(),
            new SubmitVocabularyRequest(new List<SubmitVocabularyAnswerRequest>
            {
                new(10, " КОШКА "),
                new(11, "wrong")
            }));

        Assert.True(result.IsSuccess);
        Assert.Equal(1, result.Value!.Score);
        Assert.Equal(2, result.Value.MaxScore);
        Assert.Equal("КОШКА", result.Value.Answers[0].Given);
        Assert.True(result.Value.Answers[0].IsCorrect);
        Assert.False(result.Value.Answers[1].IsCorrect);
    }

    [Fact]
    public void Vocabulary_accepts_any_translation_variant()
    {
        var result = ExerciseAnswerGrader.GradeVocabulary(VocabularyExercise(),
            new SubmitVocabularyRequest(new List<SubmitVocabularyAnswerRequest>
            {
                new(10, " КОТ "),
                new(11, "собака")
            }));

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value!.Score);
        Assert.All(result.Value.Answers, answer => Assert.True(answer.IsCorrect));
    }

    [Fact]
    public void Vocabulary_rejects_duplicate_and_foreign_ids_with_conflict()
    {
        var duplicate = ExerciseAnswerGrader.GradeVocabulary(VocabularyExercise(),
            new SubmitVocabularyRequest(new List<SubmitVocabularyAnswerRequest>
            {
                new(10, "кошка"),
                new(10, "кошка")
            }));
        var foreign = ExerciseAnswerGrader.GradeVocabulary(VocabularyExercise(),
            new SubmitVocabularyRequest(new List<SubmitVocabularyAnswerRequest>
            {
                new(999, "кошка")
            }));

        Assert.Equal(ServiceErrorKind.Conflict, duplicate.Error);
        Assert.Equal(ServiceErrorKind.Conflict, foreign.Error);
    }

    [Fact]
    public void Gap_fill_accepts_any_of_accepted_answers()
    {
        var result = ExerciseAnswerGrader.GradeGapFill(GapFillExercise(),
            new SubmitGapFillRequest(new List<SubmitGapFillAnswerRequest>
            {
                new(21, "Stay")
            }));

        Assert.True(result.IsSuccess);
        Assert.Equal(1, result.Value!.Score);
        Assert.Equal(1, result.Value.MaxScore);
        Assert.True(result.Value.Answers[0].IsCorrect);
    }

    [Fact]
    public void Gap_fill_rejects_duplicate_blank_and_foreign_blank()
    {
        var duplicate = ExerciseAnswerGrader.GradeGapFill(GapFillExercise(),
            new SubmitGapFillRequest(new List<SubmitGapFillAnswerRequest>
            {
                new(21, "live"),
                new(21, "stay")
            }));
        var foreign = ExerciseAnswerGrader.GradeGapFill(GapFillExercise(),
            new SubmitGapFillRequest(new List<SubmitGapFillAnswerRequest>
            {
                new(999, "live")
            }));

        Assert.Equal(ServiceErrorKind.Conflict, duplicate.Error);
        Assert.Equal(ServiceErrorKind.Conflict, foreign.Error);
    }

    [Fact]
    public void Sentence_build_checks_order_and_rejects_foreign_word()
    {
        var correct = ExerciseAnswerGrader.GradeSentenceBuild(SentenceBuildExercise(),
            new SubmitSentenceBuildRequest(new List<SubmitSentenceBuildAnswerRequest>
            {
                new(30, new List<int> { 31, 32 })
            }));
        var wrongOrder = ExerciseAnswerGrader.GradeSentenceBuild(SentenceBuildExercise(),
            new SubmitSentenceBuildRequest(new List<SubmitSentenceBuildAnswerRequest>
            {
                new(30, new List<int> { 32, 31 })
            }));
        var foreignWord = ExerciseAnswerGrader.GradeSentenceBuild(SentenceBuildExercise(),
            new SubmitSentenceBuildRequest(new List<SubmitSentenceBuildAnswerRequest>
            {
                new(30, new List<int> { 31, 999 })
            }));

        Assert.True(correct.IsSuccess);
        Assert.Equal(1, correct.Value!.Score);
        Assert.Equal("I want", correct.Value.Answers[0].Given);
        Assert.True(correct.Value.Answers[0].IsCorrect);
        Assert.False(wrongOrder.Value!.Answers[0].IsCorrect);
        Assert.Equal(ServiceErrorKind.Conflict, foreignWord.Error);
    }
}
