using FluentValidation.TestHelper;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Validators;

namespace TutorPupil.Application.Tests;

public class CreatePupilRequestValidatorTests
{
    private readonly CreatePupilRequestValidator _validator = new();

    [Fact]
    public void Valid_request_has_no_errors()
    {
        var result = _validator.TestValidate(new CreatePupilRequest("Ivan", 5, "ivan@example.com"));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Empty_name_is_rejected()
    {
        var result = _validator.TestValidate(new CreatePupilRequest("", 5, "ivan@example.com"));

        result.ShouldHaveValidationErrorFor(x => x.Name);
    }

    [Fact]
    public void Empty_contact_info_is_rejected()
    {
        var result = _validator.TestValidate(new CreatePupilRequest("Ivan", 5, ""));

        result.ShouldHaveValidationErrorFor(x => x.ContactInfo);
    }
}
