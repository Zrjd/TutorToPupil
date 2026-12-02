using FluentValidation.TestHelper;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Validators;

namespace TutorPupil.Application.Tests;

public class CreateTutorRequestValidatorTests
{
    private readonly CreateTutorRequestValidator _validator = new();

    [Fact]
    public void Valid_request_has_no_errors()
    {
        var result = _validator.TestValidate(new CreateTutorRequest("Anna", "Math", 25m));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Empty_name_is_rejected()
    {
        var result = _validator.TestValidate(new CreateTutorRequest("", "Math", 25m));

        result.ShouldHaveValidationErrorFor(x => x.Name);
    }

    [Fact]
    public void Name_longer_than_100_characters_is_rejected()
    {
        var result = _validator.TestValidate(new CreateTutorRequest(new string('a', 101), "Math", 25m));

        result.ShouldHaveValidationErrorFor(x => x.Name);
    }

    [Fact]
    public void Empty_subject_is_rejected()
    {
        var result = _validator.TestValidate(new CreateTutorRequest("Anna", "", 25m));

        result.ShouldHaveValidationErrorFor(x => x.Subject);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Non_positive_rate_is_rejected(decimal rate)
    {
        var result = _validator.TestValidate(new CreateTutorRequest("Anna", "Math", rate));

        result.ShouldHaveValidationErrorFor(x => x.HourlyRate);
    }
}
