using TutorPupil.Application.DTO;
using TutorPupil.Application.Services;
using Microsoft.EntityFrameworkCore;
using TutorPupil.Infrastructure.Entities;

namespace TutorPupil.Infrastructure.Data
{
    public class AssignmentRepository : IAssignmentService
    {
        private readonly AppDbContext _db;

        public AssignmentRepository(AppDbContext db) => _db = db;

        public AssignmentRepository()
        {
        }

        public async Task<List<AssignmentDto>> GetAllAsync()
        {
            return await _db.Assignments
                .AsNoTracking()
                .Select(a => new AssignmentDto(
                    a.Id, a.ExerciseId, a.TutorId, a.GroupId, a.PupilId,
                    a.AssignedAt, a.DueAt, a.IsLocked))
                .ToListAsync();
        }

        public async Task<AssignmentDto?> GetByIdAsync(int id)
        {
            var a = await _db.Assignments.FindAsync(id);
            return a is null ? null : new AssignmentDto(
                a.Id, a.ExerciseId, a.TutorId, a.GroupId, a.PupilId,
                a.AssignedAt, a.DueAt, a.IsLocked);
        }

        public async Task<AssignmentDto> CreateAsync(int exerciseId, int tutorId, int? groupId, int? pupilId, DateTime assignedAt, DateTime? dueAt, bool isLocked)
        {
            var entity = new AssignmentEntity
            {
                ExerciseId = exerciseId,
                TutorId = tutorId,
                GroupId = groupId,
                PupilId = pupilId,
                AssignedAt = assignedAt,
                DueAt = dueAt,
                IsLocked = isLocked
            };
            _db.Assignments.Add(entity);
            await _db.SaveChangesAsync();
            return new AssignmentDto(
                entity.Id, entity.ExerciseId, entity.TutorId, entity.GroupId, entity.PupilId,
                entity.AssignedAt, entity.DueAt, entity.IsLocked);
        }
    }
}