// src/TutorPupil.Infrastructure/Entities/SubmissionEntity.cs
namespace TutorPupil.Infrastructure.Entities;

/// <summary>One attempt by one pupil. Append-only: a new attempt is a new row.</summary>
public class SubmissionEntity
{
    public int Id { get; set; }
    public int AssignmentId { get; set; }
    public int PupilId { get; set; }

    /// <summary>Starts at 1. No attempt cap.</summary>
    public int AttemptNumber { get; set; }

    public int Score { get; set; }
    public int MaxScore { get; set; }

    /// <summary>InProgress or Submitted.</summary>
    public string Status { get; set; } = "InProgress";

    public DateTime StartedAt { get; set; }
    public DateTime? SubmittedAt { get; set; }

    public AssignmentEntity Assignment { get; set; } = null!;
    public PupilEntity Pupil { get; set; } = null!;
}
