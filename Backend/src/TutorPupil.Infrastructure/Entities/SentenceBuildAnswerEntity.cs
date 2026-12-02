// src/TutorPupil.Infrastructure/Entities/SentenceBuildAnswerEntity.cs
namespace TutorPupil.Infrastructure.Entities;

public class SentenceBuildAnswerEntity
{
    public int Id { get; set; }
    public int SubmissionId { get; set; }
    public int ItemId { get; set; }

    /// <summary>JSON array of SentenceBuildWords.Id in the order the pupil chose.</summary>
    public string SelectedWordIds { get; set; } = "[]";

    public bool IsCorrect { get; set; }

    public SubmissionEntity Submission { get; set; } = null!;
    public SentenceBuildItemEntity Item { get; set; } = null!;
}
