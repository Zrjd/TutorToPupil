// src/TutorPupil.Infrastructure/Entities/GapFillAnswerEntity.cs
namespace TutorPupil.Infrastructure.Entities;

public class GapFillAnswerEntity
{
    public int Id { get; set; }
    public int SubmissionId { get; set; }
    public int BlankId { get; set; }
    public string GivenText { get; set; } = string.Empty;
    public bool IsCorrect { get; set; }

    public SubmissionEntity Submission { get; set; } = null!;
    public GapFillBlankEntity Blank { get; set; } = null!;
}
