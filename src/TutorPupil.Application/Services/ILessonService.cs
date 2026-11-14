// src/TutorPupil.Application/Services/ITutorService.cs
using TutorPupil.Application.DTO;

namespace TutorPupil.Application.Services
{

    // src/TutorPupil.Application/Services/ILessonService.cs
    public interface ILessonService
    {
        Task<List<LessonDto>> GetAllAsync();
        Task<LessonDto> ScheduleAsync(int tutorId, int pupilId, DateTime scheduledAt, int durationMinutes);
    }
}