using FluentValidation.TestHelper;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Validators;

namespace TutorPupil.Application.Tests;

public class ScheduleLessonRequestValidatorTests
{
    private readonly ScheduleLessonRequestValidator _validator = new();

    [Fact]
    public void Valid_request_has_no_errors()
    {
        var result = _validator.TestValidate(
            new ScheduleLessonRequest(1, 2, DateTime.UtcNow.AddDays(1), 60));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Missing_tutor_is_rejected()
    {
        var result = _validator.TestValidate(
            new ScheduleLessonRequest(0, 2, DateTime.UtcNow.AddDays(1), 60));

        result.ShouldHaveValidationErrorFor(x => x.TutorId);
    }

    [Fact]
    public void Missing_pupil_is_rejected()
    {
        var result = _validator.TestValidate(
            new ScheduleLessonRequest(1, 0, DateTime.UtcNow.AddDays(1), 60));

        result.ShouldHaveValidationErrorFor(x => x.PupilId);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-30)]
    public void Non_positive_duration_is_rejected(int duration)
    {
        var result = _validator.TestValidate(
            new ScheduleLessonRequest(1, 2, DateTime.UtcNow.AddDays(1), duration));

        result.ShouldHaveValidationErrorFor(x => x.DurationMinutes);
    }
}
