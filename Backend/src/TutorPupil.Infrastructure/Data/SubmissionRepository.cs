using TutorPupil.Application.DTO;
using TutorPupil.Application.Services;
using Microsoft.EntityFrameworkCore;
using TutorPupil.Infrastructure.Entities;

namespace TutorPupil.Infrastructure.Data
{
    public class SubmissionRepository : ISubmissionService
    {
        private readonly AppDbContext _db;

        public SubmissionRepository(AppDbContext db) => _db = db;

        public SubmissionRepository()
        {
        }

        public async Task<List<SubmissionDto>> GetAllAsync()
        {
            return await _db.Submissions
                .AsNoTracking()
                .Select(s => new SubmissionDto(
                    s.Id, s.AssignmentId, s.PupilId, s.AttemptNumber, s.Score,
                    s.MaxScore, s.Status, s.StartedAt, s.SubmittedAt))
                .ToListAsync();
        }

        public async Task<SubmissionDto?> GetByIdAsync(int id)
        {
            var s = await _db.Submissions.FindAsync(id);
            return s is null ? null : new SubmissionDto(
                s.Id, s.AssignmentId, s.PupilId, s.AttemptNumber, s.Score,
                s.MaxScore, s.Status, s.StartedAt, s.SubmittedAt);
        }

        public async Task<SubmissionDto> CreateAsync(int assignmentId, int pupilId, int attemptNumber, int score, int maxScore, string status, DateTime startedAt, DateTime? submittedAt)
        {
            var entity = new SubmissionEntity
            {
                AssignmentId = assignmentId,
                PupilId = pupilId,
                AttemptNumber = attemptNumber,
                Score = score,
                MaxScore = maxScore,
                Status = status,
                StartedAt = startedAt,
                SubmittedAt = submittedAt
            };
            _db.Submissions.Add(entity);
            await _db.SaveChangesAsync();
            return new SubmissionDto(
                entity.Id, entity.AssignmentId, entity.PupilId, entity.AttemptNumber, entity.Score,
                entity.MaxScore, entity.Status, entity.StartedAt, entity.SubmittedAt);
        }
    }
}