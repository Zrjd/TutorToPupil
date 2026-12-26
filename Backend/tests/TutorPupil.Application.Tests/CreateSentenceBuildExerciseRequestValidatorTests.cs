using FluentValidation.TestHelper;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Validators;

namespace TutorPupil.Application.Tests;

public class CreateSentenceBuildExerciseRequestValidatorTests
{
    private readonly CreateSentenceBuildExerciseRequestValidator _validator = new();

    private static CreateSentenceBuildExerciseRequest SingleItem(
        string original = "I want to drink",
        string translation = "Я хочу пить",
        List<string>? extraWords = null) =>
        new("Wants", new List<CreateSentenceBuildItemRequest>
        {
            new(original, translation, extraWords)
        });

    [Fact]
    public void Valid_request_with_extra_words_has_no_errors()
    {
        var request = SingleItem(extraWords: new List<string> { "cold", "tea" });

        var result = _validator.TestValidate(request);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Valid_request_without_extra_words_has_no_errors()
    {
        var request = SingleItem(extraWords: null);

        var result = _validator.TestValidate(request);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Empty_original_is_rejected()
    {
        var request = SingleItem(original: "   ");

        var result = _validator.TestValidate(request);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Empty_translation_is_rejected()
    {
        var request = SingleItem(translation: "");

        var result = _validator.TestValidate(request);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Too_many_words_including_extras_is_rejected()
    {
        var original = string.Join(" ", Enumerable.Repeat("word", 50));
        var request = SingleItem(original: original, extraWords: new List<string> { "extra" });

        var result = _validator.TestValidate(request);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Empty_extra_word_is_rejected()
    {
        var request = SingleItem(extraWords: new List<string> { "cold", " " });

        var result = _validator.TestValidate(request);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Too_long_word_is_rejected()
    {
        var request = SingleItem(original: new string('a', 101) + " want");

        var result = _validator.TestValidate(request);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Legacy_words_request_with_distractors_is_valid()
    {
        var request = new CreateSentenceBuildExerciseRequest(
            "Wants",
            new List<CreateSentenceBuildItemRequest>
            {
                new(null, "Я хочу пить", null, new List<CreateSentenceBuildWordRequest>
                {
                    new("I", 1),
                    new("want", 2),
                    new("to", 3),
                    new("drink", 4),
                    new("cold", null)
                })
            });

        var result = _validator.TestValidate(request);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Legacy_answer_position_gap_is_rejected()
    {
        var request = new CreateSentenceBuildExerciseRequest(
            "Wants",
            new List<CreateSentenceBuildItemRequest>
            {
                new(null, "Я хочу пить", null, new List<CreateSentenceBuildWordRequest>
                {
                    new("I", 1),
                    new("want", 3)
                })
            });

        var result = _validator.TestValidate(request);

        Assert.False(result.IsValid);
    }
}
