// src/TutorPupil.Application/DTO/LessonDto.cs
namespace TutorPupil.Application.DTO
{
    /// <summary>Онлайн-занятие между преподавателем и учеником.</summary>
    /// <param name="Id">Идентификатор занятия.</param>
    /// <param name="TutorId">Идентификатор преподавателя.</param>
    /// <param name="PupilId">Идентификатор ученика.</param>
    /// <param name="ScheduledAt">Плановое время начала в UTC.</param>
    /// <param name="DurationMinutes">Длительность в минутах.</param>
    /// <param name="Status">Статус: Scheduled, Completed или Cancelled.</param>
    public record LessonDto(
        int Id,
        int TutorId,
        int PupilId,
        DateTime ScheduledAt,
        int DurationMinutes,
        string Status
    );
}
