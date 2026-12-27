using FluentValidation.TestHelper;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Validators;

namespace TutorPupil.Application.Tests;

public class UploadMediaFileRequestValidatorTests
{
    private readonly UploadMediaFileRequestValidator _validator = new();

    private static UploadMediaFileRequest Valid(
        string fileName = "cat.png",
        string contentType = "image/png",
        long sizeBytes = 10) =>
        new(fileName, contentType, sizeBytes, new MemoryStream(new byte[10]));

    [Fact]
    public void Valid_request_has_no_errors()
    {
        var result = _validator.TestValidate(Valid());

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Empty_file_name_is_rejected()
    {
        var result = _validator.TestValidate(Valid(fileName: " "));

        result.ShouldHaveValidationErrorFor(x => x.OriginalFileName);
    }

    [Fact]
    public void Long_file_name_is_rejected()
    {
        var result = _validator.TestValidate(Valid(fileName: new string('a', 261)));

        result.ShouldHaveValidationErrorFor(x => x.OriginalFileName);
    }

    [Fact]
    public void Empty_file_is_rejected()
    {
        var result = _validator.TestValidate(Valid(sizeBytes: 0));

        result.ShouldHaveValidationErrorFor(x => x.SizeBytes);
    }

    [Fact]
    public void File_larger_than_100_kb_is_rejected()
    {
        var result = _validator.TestValidate(Valid(sizeBytes: MediaImageRules.MaxBytes + 1));

        result.ShouldHaveValidationErrorFor(x => x.SizeBytes);
    }

    [Fact]
    public void Exactly_100_kb_is_accepted()
    {
        var result = _validator.TestValidate(Valid(sizeBytes: MediaImageRules.MaxBytes));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Missing_content_is_rejected()
    {
        var request = new UploadMediaFileRequest("cat.png", "image/png", 10, null!);

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.Content);
    }
}
