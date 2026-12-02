using FluentValidation.TestHelper;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Validators;

namespace TutorPupil.Application.Tests;

public class SubmitPupilAnswersValidatorTests
{
    [Fact]
    public void Vocabulary_answers_empty_are_rejected()
    {
        var result = new SubmitVocabularyRequestValidator()
            .TestValidate(new SubmitVocabularyRequest(new List<SubmitVocabularyAnswerRequest>()));

        result.ShouldHaveValidationErrorFor(x => x.Answers);
    }

    [Fact]
    public void Vocabulary_blank_text_and_zero_id_are_rejected()
    {
        var result = new SubmitVocabularyRequestValidator().TestValidate(
            new SubmitVocabularyRequest(new List<SubmitVocabularyAnswerRequest>
            {
                new(0, "")
            }));

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Gap_fill_valid_request_has_no_errors()
    {
        var result = new SubmitGapFillRequestValidator().TestValidate(
            new SubmitGapFillRequest(new List<SubmitGapFillAnswerRequest>
            {
                new(3, "go")
            }));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Sentence_build_without_selected_words_is_rejected()
    {
        var result = new SubmitSentenceBuildRequestValidator().TestValidate(
            new SubmitSentenceBuildRequest(new List<SubmitSentenceBuildAnswerRequest>
            {
                new(1, new List<int>())
            }));

        Assert.False(result.IsValid);
    }
}
