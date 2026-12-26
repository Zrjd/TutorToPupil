namespace TutorPupil.Infrastructure.Entities;

public class TutorStudentLinkEntity
{
    public int Id { get; set; }
    public int TutorId { get; set; }
    public int PupilId { get; set; }
    public bool IsActive { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }

    public TutorEntity Tutor { get; set; } = null!;
    public PupilEntity Pupil { get; set; } = null!;
}
