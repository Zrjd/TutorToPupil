// src/TutorPupil.Infrastructure/Entities/AssignmentEntity.cs
namespace TutorPupil.Infrastructure.Entities;

public class AssignmentEntity
{
    public int Id { get; set; }
    public int ExerciseId { get; set; }
    public int TutorId { get; set; }

    /// <summary>Set when the assignment targets a whole group.</summary>
    public int? GroupId { get; set; }

    /// <summary>Set when the assignment targets one pupil.</summary>
    public int? PupilId { get; set; }

    public DateTime AssignedAt { get; set; }
    public DateTime? DueAt { get; set; }

    /// <summary>Set by the application when the first attempt starts. Locks exercise edits.</summary>
    public bool IsLocked { get; set; }

    /// <summary>Выдача создана учеником самостоятельно из каталога общедоступных упражнений.</summary>
    public bool IsSelfAssigned { get; set; }

    public ExerciseEntity Exercise { get; set; } = null!;
    public TutorEntity Tutor { get; set; } = null!;
    public GroupEntity? Group { get; set; }
    public PupilEntity? Pupil { get; set; }
    public ICollection<SubmissionEntity> Submissions { get; set; } = new List<SubmissionEntity>();
}
