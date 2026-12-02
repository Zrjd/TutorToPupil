// src/TutorPupil.Infrastructure/Entities/GroupEntity.cs
namespace TutorPupil.Infrastructure.Entities;

public class GroupEntity
{
    public int Id { get; set; }
    public int TutorId { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public bool IsArchived { get; set; }

    public TutorEntity Tutor { get; set; } = null!;
    public ICollection<GroupMemberEntity> Members { get; set; } = new List<GroupMemberEntity>();
}
