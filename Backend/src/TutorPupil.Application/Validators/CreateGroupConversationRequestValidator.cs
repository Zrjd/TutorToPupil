using FluentValidation;
using TutorPupil.Application.Requests;

namespace TutorPupil.Application.Validators;

public class CreateGroupConversationRequestValidator : AbstractValidator<CreateGroupConversationRequest>
{
    public CreateGroupConversationRequestValidator()
    {
        RuleFor(x => x.GroupId)
            .GreaterThan(0).WithMessage("Идентификатор группы должен быть положительным.");
    }
}
