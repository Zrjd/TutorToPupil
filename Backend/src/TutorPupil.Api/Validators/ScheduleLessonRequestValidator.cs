// src/TutorPupil.Api/Validators/ScheduleLessonRequestValidator.cs
using FluentValidation;

namespace TutorPupil.Api.Validators;

public class ScheduleLessonRequestValidator : AbstractValidator<ScheduleLessonRequest>
{
    public ScheduleLessonRequestValidator()
    {
        
        RuleFor(x => x.PupilId)
            .NotEmpty().WithMessage("ученик обязательно для заполнения.");
        RuleFor(x => x.TutorId)
            .NotEmpty().WithMessage("репетитора обязательно для заполнения.");
        RuleFor(x => x.ScheduledAt)
            .NotEmpty().WithMessage("Необходимо указать время занятия.");
            RuleFor(x=>x.DurationMinutes)
            .NotEmpty().WithMessage("Необходимо указать продолжительность")
            .GreaterThan(0).WithMessage("Продолжительность более 0");

      }
}