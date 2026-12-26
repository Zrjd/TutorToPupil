namespace TutorPupil.Infrastructure.Entities;

public class TutorLevelEntity
{
    public int TutorId { get; set; }
    public string LevelCode { get; set; } = string.Empty;

    public TutorEntity Tutor { get; set; } = null!;
}
