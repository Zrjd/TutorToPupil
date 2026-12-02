namespace TutorPupil.Client.Contracts.Requests;

/// <summary>Запрос на планирование онлайн-занятия.</summary>
/// <param name="TutorId">Идентификатор преподавателя.</param>
/// <param name="PupilId">Идентификатор ученика.</param>
/// <param name="ScheduledAt">Плановое время начала в UTC.</param>
/// <param name="DurationMinutes">Длительность в минутах.</param>
public record ScheduleLessonRequest(int TutorId, int PupilId, DateTime ScheduledAt, int DurationMinutes);