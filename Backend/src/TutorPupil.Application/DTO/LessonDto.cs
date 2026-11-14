// src/TutorPupil.Application/DTOs/TutorDto.cs
namespace TutorPupil.Application.DTO
{

    // src/TutorPupil.Application/DTOs/LessonDto.cs
    public record LessonDto(
        int Id,
        int TutorId,
        int PupilId,
        DateTime ScheduledAt,
        int DurationMinutes,
        string Status
    );
}