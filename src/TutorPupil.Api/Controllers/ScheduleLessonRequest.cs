public record ScheduleLessonRequest(int TutorId, int PupilId, DateTime ScheduledAt, int DurationMinutes);
public record CreatePupilRequest(string Name, int Grade, string ContactInfo);