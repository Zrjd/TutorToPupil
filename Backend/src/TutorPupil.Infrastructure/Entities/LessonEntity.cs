// src/TutorPupil.Infrastructure/Entities/TutorEntity.cs
// src/TutorPupil.Infrastructure/Entities/PupilEntity.cs
// src/TutorPupil.Infrastructure/Entities/LessonEntity.cs
public class LessonEntity
{
    public int Id { get; set; }
    public int TutorId { get; set; }
    public int PupilId { get; set; }
    public DateTime ScheduledAt { get; set; }
    public int DurationMinutes { get; set; }
    public string Status { get; set; } = "Scheduled"; // Scheduled, Completed, Cancelled
    
    // Навигационные свойства (для связей)
    public TutorEntity Tutor { get; set; } = null!;
    public PupilEntity Pupil { get; set; } = null!;
}