using FluentValidation;
using TutorPupil.Application.Requests;

namespace TutorPupil.Application.Validators;

public class SendMessageRequestValidator : AbstractValidator<SendMessageRequest>
{
    public SendMessageRequestValidator()
    {
        RuleFor(x => x.Body)
            .NotEmpty().WithMessage("Сообщение не может быть пустым.")
            .MaximumLength(4000).WithMessage("Сообщение не может быть длиннее 4000 символов.");
    }
}
