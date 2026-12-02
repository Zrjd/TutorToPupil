// src/TutorPupil.Infrastructure/Entities/VocabularyAnswerEntity.cs
namespace TutorPupil.Infrastructure.Entities;

public class VocabularyAnswerEntity
{
    public int Id { get; set; }
    public int SubmissionId { get; set; }
    public int ItemId { get; set; }
    public string GivenText { get; set; } = string.Empty;
    public bool IsCorrect { get; set; }

    public SubmissionEntity Submission { get; set; } = null!;
    public VocabularyItemEntity Item { get; set; } = null!;
}
