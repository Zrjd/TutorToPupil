using FluentValidation;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Services;

namespace TutorPupil.Application.Validators;

public class UpdateTutorProfileRequestValidator : AbstractValidator<UpdateTutorProfileRequest>
{
    public UpdateTutorProfileRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Bio).MaximumLength(1000);
        RuleForEach(x => x.Levels)
            .Must(CefrLevels.IsValid)
            .WithMessage("Недопустимый уровень CEFR.");
    }
}

public class CreateTutorInviteRequestValidator : AbstractValidator<CreateTutorInviteRequest>
{
    public CreateTutorInviteRequestValidator()
    {
        RuleFor(x => x.Type)
            .Must(x => x.Equals("Shared", StringComparison.OrdinalIgnoreCase) ||
                       x.Equals("Personal", StringComparison.OrdinalIgnoreCase))
            .WithMessage("Тип приглашения должен быть Shared или Personal.");
    }
}

public class ResolveInviteCodeRequestValidator : AbstractValidator<ResolveInviteCodeRequest>
{
    public ResolveInviteCodeRequestValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(32);
    }
}

public class CreateStudentRequestRequestValidator : AbstractValidator<CreateStudentRequestRequest>
{
    public CreateStudentRequestRequestValidator()
    {
        RuleFor(x => x.TutorId).GreaterThan(0);
        RuleFor(x => x.Goal).NotEmpty().MaximumLength(1000);
        RuleFor(x => x.LevelCode)
            .Must(CefrLevels.IsValid)
            .WithMessage("Недопустимый уровень CEFR.");
        RuleFor(x => x.InviteCode).MaximumLength(32);
        RuleFor(x => x.InviteToken).MaximumLength(128);
        RuleFor(x => x)
            .Must(x => !(string.IsNullOrWhiteSpace(x.InviteToken) &&
                         !string.IsNullOrWhiteSpace(x.InviteCode)))
            .WithMessage("Укажите только ссылку или только код приглашения.");
    }
}

public class EndTutoringRequestValidator : AbstractValidator<EndTutoringRequest>
{
    public EndTutoringRequestValidator()
    {
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(1000);
    }
}

public class ForgotPasswordRequestValidator : AbstractValidator<ForgotPasswordRequest>
{
    public ForgotPasswordRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
    }
}

public class ResetPasswordRequestValidator : AbstractValidator<ResetPasswordRequest>
{
    public ResetPasswordRequestValidator(Microsoft.Extensions.Options.IOptions<Microsoft.AspNetCore.Identity.IdentityOptions> identityOptions)
    {
        var minLength = identityOptions.Value.Password.RequiredLength;

        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.Token).NotEmpty();
        RuleFor(x => x.NewPassword).NotEmpty().MinimumLength(minLength);
    }
}
