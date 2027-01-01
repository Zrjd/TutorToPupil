using FluentValidation.TestHelper;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Validators;

namespace TutorPupil.Application.Tests;

public class DictionaryRequestValidatorTests
{
    [Theory]
    [InlineData("e")]
    [InlineData("english!")]
    [InlineData("")]
    public void Create_with_invalid_source_language_is_rejected(string language)
    {
        var result = new CreateDictionaryEntryRequestValidator().TestValidate(
            new CreateDictionaryEntryRequest(language, "ru", "cat", new[] { "кошка" }, null, null));

        result.ShouldHaveValidationErrorFor(x => x.SourceLanguage);
    }

    [Fact]
    public void Create_with_valid_data_has_no_errors()
    {
        var result = new CreateDictionaryEntryRequestValidator().TestValidate(
            new CreateDictionaryEntryRequest("en", "ru", "cat", new[] { "кошка" }, null, "https://example.com/cat.png"));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Create_without_translations_is_rejected()
    {
        var result = new CreateDictionaryEntryRequestValidator().TestValidate(
            new CreateDictionaryEntryRequest("en", "ru", "cat", Array.Empty<string>(), null, null));

        result.ShouldHaveValidationErrorFor(x => x.Translations);
    }

    [Fact]
    public void Create_with_many_variants_is_accepted()
    {
        var result = new CreateDictionaryEntryRequestValidator().TestValidate(
            new CreateDictionaryEntryRequest(
                "en", "ru", "dog", new[] { "пёс", "собака", "собачка" }, null, null));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Create_with_two_image_sources_is_rejected()
    {
        var result = new CreateDictionaryEntryRequestValidator().TestValidate(
            new CreateDictionaryEntryRequest("en", "ru", "cat", new[] { "кошка" }, 1, "https://example.com/cat.png"));

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Update_with_empty_word_is_rejected()
    {
        var result = new UpdateDictionaryEntryRequestValidator().TestValidate(
            new UpdateDictionaryEntryRequest("en", "ru", "", new[] { "кошка" }, null, null));

        result.ShouldHaveValidationErrorFor(x => x.Word);
    }

    [Fact]
    public void Vocabulary_accepts_item_with_dictionary_entry_only()
    {
        var result = new CreateVocabularyExerciseRequestValidator().TestValidate(
            new CreateVocabularyExerciseRequest(
                "Animals",
                new List<CreateVocabularyItemRequest>
                {
                    new(null, null, null, null, 5)
                },
                "en",
                "ru"));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Vocabulary_rejects_item_with_dictionary_entry_and_manual_fields()
    {
        var result = new CreateVocabularyExerciseRequestValidator().TestValidate(
            new CreateVocabularyExerciseRequest(
                "Animals",
                new List<CreateVocabularyItemRequest>
                {
                    new("cat", new[] { "кошка" }, null, null, 5)
                }));

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Vocabulary_rejects_missing_manual_fields_without_dictionary_entry()
    {
        var result = new CreateVocabularyExerciseRequestValidator().TestValidate(
            new CreateVocabularyExerciseRequest(
                "Animals",
                new List<CreateVocabularyItemRequest>
                {
                    new(null, null, null, null, null)
                }));

        Assert.False(result.IsValid);
    }
}
