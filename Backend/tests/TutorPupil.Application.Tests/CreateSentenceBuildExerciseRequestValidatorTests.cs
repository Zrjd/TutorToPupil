using FluentValidation.TestHelper;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Validators;

namespace TutorPupil.Application.Tests;

public class CreateSentenceBuildExerciseRequestValidatorTests
{
    private readonly CreateSentenceBuildExerciseRequestValidator _validator = new();

    private static CreateSentenceBuildExerciseRequest SingleItem(
        params CreateSentenceBuildWordRequest[] words) =>
        new("Wants", new List<CreateSentenceBuildItemRequest>
        {
            new("Я хочу пить", words.ToList())
        });

    [Fact]
    public void Valid_request_with_distractors_has_no_errors()
    {
        var request = SingleItem(
            new("I", 1),
            new("want", 2),
            new("to", 3),
            new("drink", 4),
            new("cold", null));

        var result = _validator.TestValidate(request);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Answer_position_gap_is_rejected()
    {
        var request = SingleItem(new CreateSentenceBuildWordRequest("I", 1), new CreateSentenceBuildWordRequest("want", 3));

        var result = _validator.TestValidate(request);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Duplicate_answer_position_is_rejected()
    {
        var request = SingleItem(new CreateSentenceBuildWordRequest("I", 1), new CreateSentenceBuildWordRequest("want", 1));

        var result = _validator.TestValidate(request);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Item_without_answer_words_is_rejected()
    {
        var request = SingleItem(new CreateSentenceBuildWordRequest("cold", null));

        var result = _validator.TestValidate(request);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Empty_word_is_rejected()
    {
        var request = SingleItem(new CreateSentenceBuildWordRequest("", 1));

        var result = _validator.TestValidate(request);

        Assert.False(result.IsValid);
    }
}
