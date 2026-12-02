// src/TutorPupil.Infrastructure/Entities/MessageEntity.cs
namespace TutorPupil.Infrastructure.Entities;

public class MessageEntity
{
    public int Id { get; set; }
    public int ConversationId { get; set; }
    public int SenderUserId { get; set; }
    public string Body { get; set; } = string.Empty;
    public DateTime SentAt { get; set; }

    public ConversationEntity Conversation { get; set; } = null!;
    public UserEntity SenderUser { get; set; } = null!;
}
