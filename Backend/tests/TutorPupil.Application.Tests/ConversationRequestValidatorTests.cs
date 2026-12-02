using FluentValidation.TestHelper;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Validators;

namespace TutorPupil.Application.Tests;

public class ConversationRequestValidatorTests
{
    [Fact]
    public void Direct_with_non_positive_pupil_id_is_rejected()
    {
        var result = new CreateDirectConversationRequestValidator()
            .TestValidate(new CreateDirectConversationRequest(0));

        result.ShouldHaveValidationErrorFor(x => x.PupilId);
    }

    [Fact]
    public void Direct_with_valid_pupil_id_has_no_errors()
    {
        var result = new CreateDirectConversationRequestValidator()
            .TestValidate(new CreateDirectConversationRequest(7));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Group_with_non_positive_group_id_is_rejected()
    {
        var result = new CreateGroupConversationRequestValidator()
            .TestValidate(new CreateGroupConversationRequest(-1));

        result.ShouldHaveValidationErrorFor(x => x.GroupId);
    }

    [Fact]
    public void Message_with_empty_body_is_rejected()
    {
        var result = new SendMessageRequestValidator()
            .TestValidate(new SendMessageRequest(""));

        result.ShouldHaveValidationErrorFor(x => x.Body);
    }

    [Fact]
    public void Message_longer_than_limit_is_rejected()
    {
        var result = new SendMessageRequestValidator()
            .TestValidate(new SendMessageRequest(new string('a', 4001)));

        result.ShouldHaveValidationErrorFor(x => x.Body);
    }

    [Fact]
    public void Message_with_valid_body_has_no_errors()
    {
        var result = new SendMessageRequestValidator()
            .TestValidate(new SendMessageRequest("Hello"));

        result.ShouldNotHaveAnyValidationErrors();
    }
}
