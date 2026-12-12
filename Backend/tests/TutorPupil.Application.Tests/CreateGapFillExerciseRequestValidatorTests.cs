using FluentValidation.TestHelper;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Validators;

namespace TutorPupil.Application.Tests;

public class CreateGapFillExerciseRequestValidatorTests
{
    private readonly CreateGapFillExerciseRequestValidator _validator = new();

    private static CreateGapFillExerciseRequest SingleItem(string text, int blankCount) =>
        new("Daily routine", new List<CreateGapFillItemRequest>
        {
            new(text, Enumerable.Range(0, blankCount)
                .Select(_ => new CreateGapFillBlankRequest(new List<string> { "go" }))
                .ToList())
        });

    [Fact]
    public void Valid_request_has_no_errors()
    {
        var result = _validator.TestValidate(SingleItem("I ___ to school.", 1));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Blank_count_mismatch_is_rejected()
    {
        var result = _validator.TestValidate(SingleItem("I ___ to ___ every day.", 1));

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Text_without_blanks_is_rejected()
    {
        var result = _validator.TestValidate(SingleItem("I go to school.", 0));

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Empty_accepted_answers_are_rejected()
    {
        var request = new CreateGapFillExerciseRequest("Daily routine", new List<CreateGapFillItemRequest>
        {
            new("I ___ to school.", new List<CreateGapFillBlankRequest>
            {
                new(new List<string>())
            })
        });

        var result = _validator.TestValidate(request);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Empty_title_is_rejected()
    {
        var request = SingleItem("I ___ to school.", 1) with { Title = "" };

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.Title);
    }

    [Fact]
    public void Distractors_are_optional_and_allowed()
    {
        var request = new CreateGapFillExerciseRequest("Daily routine", new List<CreateGapFillItemRequest>
        {
            new("I ___ to school.", new List<CreateGapFillBlankRequest>
            {
                new(new List<string> { "go" })
            },
            new List<string> { "run", "sleep" })
        });

        var result = _validator.TestValidate(request);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Blank_distractor_is_rejected()
    {
        var request = new CreateGapFillExerciseRequest("Daily routine", new List<CreateGapFillItemRequest>
        {
            new("I ___ to school.", new List<CreateGapFillBlankRequest>
            {
                new(new List<string> { "go" })
            },
            new List<string> { " " })
        });

        var result = _validator.TestValidate(request);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Too_many_distractors_are_rejected()
    {
        var distractors = Enumerable.Range(0, CreateGapFillExerciseRequestValidator.MaxDistractorsPerItem + 1)
            .Select(i => $"word{i}")
            .ToList();
        var request = new CreateGapFillExerciseRequest("Daily routine", new List<CreateGapFillItemRequest>
        {
            new("I ___ to school.", new List<CreateGapFillBlankRequest>
            {
                new(new List<string> { "go" })
            },
            distractors)
        });

        var result = _validator.TestValidate(request);

        Assert.False(result.IsValid);
    }
}
