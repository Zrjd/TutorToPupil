using FluentValidation.TestHelper;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Validators;

namespace TutorPupil.Application.Tests;

public class CreateVocabularyExerciseRequestValidatorTests
{
    private readonly CreateVocabularyExerciseRequestValidator _validator = new();

    private static CreateVocabularyExerciseRequest Valid(
        int? imageMediaFileId = null,
        string? externalImageUrl = null) =>
        new("Animals", new List<CreateVocabularyItemRequest>
        {
            new("cat", new[] { "кошка" }, imageMediaFileId, externalImageUrl)
        });

    [Fact]
    public void Valid_request_has_no_errors()
    {
        var result = _validator.TestValidate(Valid());

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Empty_title_is_rejected()
    {
        var request = Valid() with { Title = "" };

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.Title);
    }

    [Fact]
    public void Empty_items_are_rejected()
    {
        var request = new CreateVocabularyExerciseRequest("Animals", new List<CreateVocabularyItemRequest>());

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.Items);
    }

    [Fact]
    public void Empty_word_is_rejected()
    {
        var request = new CreateVocabularyExerciseRequest("Animals", new List<CreateVocabularyItemRequest>
        {
            new("", new[] { "кошка" }, null, null)
        });

        var result = _validator.TestValidate(request);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Stored_and_external_image_together_are_rejected()
    {
        var request = Valid(imageMediaFileId: 5, externalImageUrl: "https://example.com/cat.png");

        var result = _validator.TestValidate(request);

        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData("not a url")]
    [InlineData("ftp://example.com/cat.png")]
    public void Invalid_external_image_url_is_rejected(string url)
    {
        var request = Valid(externalImageUrl: url);

        var result = _validator.TestValidate(request);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Valid_external_image_url_is_accepted()
    {
        var request = Valid(externalImageUrl: "https://example.com/cat.png");

        var result = _validator.TestValidate(request);

        result.ShouldNotHaveAnyValidationErrors();
    }
}
