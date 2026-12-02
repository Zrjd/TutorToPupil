// src/TutorPupil.Infrastructure/Entities/ConversationEntity.cs
namespace TutorPupil.Infrastructure.Entities;

public class ConversationEntity
{
    public int Id { get; set; }

    /// <summary>Direct or Group.</summary>
    public string Kind { get; set; } = string.Empty;

    /// <summary>Set for a group conversation, null for a direct one.</summary>
    public int? GroupId { get; set; }

    public int CreatedByUserId { get; set; }
    public DateTime CreatedAt { get; set; }

    public GroupEntity? Group { get; set; }
    public UserEntity CreatedByUser { get; set; } = null!;
    public ICollection<ConversationParticipantEntity> Participants { get; set; } = new List<ConversationParticipantEntity>();
    public ICollection<MessageEntity> Messages { get; set; } = new List<MessageEntity>();
}
