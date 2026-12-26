namespace TutorPupil.Infrastructure.Entities;

public class TutorStudentRequestEntity
{
    public int Id { get; set; }
    public int TutorId { get; set; }
    public int PupilId { get; set; }
    public string Goal { get; set; } = string.Empty;
    public string LevelCode { get; set; } = string.Empty;

    /// <summary>Pending, Declined or Accepted.</summary>
    public string Status { get; set; } = string.Empty;

    public int ConversationId { get; set; }
    public int? InviteId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? RespondedAt { get; set; }

    public TutorEntity Tutor { get; set; } = null!;
    public PupilEntity Pupil { get; set; } = null!;
    public ConversationEntity Conversation { get; set; } = null!;
    public TutorInviteEntity? Invite { get; set; }
}
