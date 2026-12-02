using FluentValidation.TestHelper;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Validators;

namespace TutorPupil.Application.Tests;

public class GroupRequestValidatorTests
{
    [Fact]
    public void Create_with_empty_name_is_rejected()
    {
        var result = new CreateGroupRequestValidator()
            .TestValidate(new CreateGroupRequest(""));

        result.ShouldHaveValidationErrorFor(x => x.Name);
    }

    [Fact]
    public void Create_with_valid_name_has_no_errors()
    {
        var result = new CreateGroupRequestValidator()
            .TestValidate(new CreateGroupRequest("Beginners"));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Update_with_too_long_name_is_rejected()
    {
        var result = new UpdateGroupRequestValidator()
            .TestValidate(new UpdateGroupRequest(new string('a', 201)));

        result.ShouldHaveValidationErrorFor(x => x.Name);
    }

    [Fact]
    public void Add_member_with_non_positive_pupil_id_is_rejected()
    {
        var result = new AddGroupMemberRequestValidator()
            .TestValidate(new AddGroupMemberRequest(0));

        result.ShouldHaveValidationErrorFor(x => x.PupilId);
    }

    [Fact]
    public void Add_member_with_valid_pupil_id_has_no_errors()
    {
        var result = new AddGroupMemberRequestValidator()
            .TestValidate(new AddGroupMemberRequest(5));

        result.ShouldNotHaveAnyValidationErrors();
    }
}
