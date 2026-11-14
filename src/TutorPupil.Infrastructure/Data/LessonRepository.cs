// src/TutorPupil.Infrastructure/Data/TutorRepository.cs
using TutorPupil.Application.DTO;
using TutorPupil.Application.Services;
using Microsoft.EntityFrameworkCore;
namespace TutorPupil.Infrastructure.Data
{
    // src/TutorPupil.Infrastructure/Data/LessonRepository.cs
    public class LessonRepository : ILessonService
    {
        private readonly AppDbContext _db;

        public LessonRepository()
        {
        }

        public LessonRepository(AppDbContext db) => _db = db;

        public async Task<List<LessonDto>> GetAllAsync()
        {
            return await _db.Lessons
                .Select(l => new LessonDto(l.Id, l.TutorId, l.PupilId, l.ScheduledAt, l.DurationMinutes, l.Status))
                .ToListAsync();
        }

        public async Task<LessonDto> ScheduleAsync(int tutorId, int pupilId, DateTime scheduledAt, int durationMinutes)
        {
            var entity = new LessonEntity
            {
                TutorId = tutorId,
                PupilId = pupilId,
                ScheduledAt = scheduledAt,
                DurationMinutes = durationMinutes,
                Status = "Scheduled"
            };
            _db.Lessons.Add(entity);
            await _db.SaveChangesAsync();
            return new LessonDto(entity.Id, entity.TutorId, entity.PupilId, entity.ScheduledAt, entity.DurationMinutes, entity.Status);
        }
    }
}