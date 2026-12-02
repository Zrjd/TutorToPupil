// src/TutorPupil.Infrastructure/Entities/LessonEntity.cs
namespace TutorPupil.Infrastructure.Entities;

public class LessonEntity
{
    public int Id { get; set; }
    public int TutorId { get; set; }
    public int PupilId { get; set; }
    public DateTime ScheduledAt { get; set; }
    public int DurationMinutes { get; set; }
    public string Status { get; set; } = "Scheduled"; // Scheduled, Completed, Cancelled

    /// <summary>Online room link. Lessons are online only.</summary>
    public string? MeetingUrl { get; set; }

    // Навигационные свойства (для связей)
    public TutorEntity Tutor { get; set; } = null!;
    public PupilEntity Pupil { get; set; } = null!;
}
