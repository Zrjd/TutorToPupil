using FluentValidation;
using TutorPupil.Application.Requests;

namespace TutorPupil.Application.Validators;

public class CreateIndividualAssignmentRequestValidator : AbstractValidator<CreateIndividualAssignmentRequest>
{
    public CreateIndividualAssignmentRequestValidator()
    {
        RuleFor(x => x.PupilId).GreaterThan(0);
        RuleFor(x => x.ExerciseId).GreaterThan(0);
    }
}
