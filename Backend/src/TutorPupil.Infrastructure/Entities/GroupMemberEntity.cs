// src/TutorPupil.Infrastructure/Entities/GroupMemberEntity.cs
namespace TutorPupil.Infrastructure.Entities;

public class GroupMemberEntity
{
    public int Id { get; set; }
    public int GroupId { get; set; }
    public int PupilId { get; set; }
    public DateTime JoinedAt { get; set; }

    public GroupEntity Group { get; set; } = null!;
    public PupilEntity Pupil { get; set; } = null!;
}
