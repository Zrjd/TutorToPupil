// src/TutorPupil.Infrastructure/Entities/ConversationParticipantEntity.cs
namespace TutorPupil.Infrastructure.Entities;

public class ConversationParticipantEntity
{
    public int ConversationId { get; set; }
    public int UserId { get; set; }
    public DateTime JoinedAt { get; set; }

    public ConversationEntity Conversation { get; set; } = null!;
    public UserEntity User { get; set; } = null!;
}
