using FluentValidation;
using TutorPupil.Application.Requests;

namespace TutorPupil.Application.Validators;

public class UploadMediaFileRequestValidator : AbstractValidator<UploadMediaFileRequest>
{
    public UploadMediaFileRequestValidator()
    {
        RuleFor(x => x.OriginalFileName)
            .NotEmpty().WithMessage("Имя файла обязательно.")
            .Must(name =>
            {
                var safe = Path.GetFileName(name);
                return !string.IsNullOrWhiteSpace(safe) && safe.Length <= 260;
            })
            .WithMessage("Имя файла не может быть пустым или длиннее 260 символов.");

        RuleFor(x => x.ContentType)
            .MaximumLength(100).WithMessage("MIME-тип файла не может быть длиннее 100 символов.");

        RuleFor(x => x.SizeBytes)
            .GreaterThan(0).WithMessage("Файл пустой.")
            .LessThanOrEqualTo(MediaImageRules.MaxBytes)
            .WithMessage("Размер файла не должен превышать 100 КБ.");

        RuleFor(x => x.Content)
            .NotNull().WithMessage("Файл не передан.");
    }
}
