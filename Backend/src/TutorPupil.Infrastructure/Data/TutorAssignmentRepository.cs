using Microsoft.EntityFrameworkCore;
using TutorPupil.Application.DTO;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Services;
using TutorPupil.Infrastructure.Entities;

namespace TutorPupil.Infrastructure.Data;

public class TutorAssignmentRepository : ITutorAssignmentService
{
    private readonly AppDbContext _db;

    public TutorAssignmentRepository(AppDbContext db) => _db = db;

    public async Task<ServiceResult<AssignmentDto>> CreateIndividualAsync(
        int userId, CreateIndividualAssignmentRequest request)
    {
        var tutorId = await _db.Tutors
            .Where(t => t.UserId == userId)
            .Select(t => (int?)t.Id)
            .FirstOrDefaultAsync();
        if (tutorId is null)
        {
            return ServiceResult<AssignmentDto>.Forbidden(
                "Учётная запись не привязана к преподавателю.");
        }

        var isActiveStudent = await _db.TutorStudentLinks.AnyAsync(l =>
            l.TutorId == tutorId.Value && l.PupilId == request.PupilId && l.IsActive);
        if (!isActiveStudent)
        {
            return ServiceResult<AssignmentDto>.Conflict(
                "Задание можно выдать только активному ученику.");
        }

        var exerciseAvailable = await _db.Exercises.AnyAsync(e =>
            e.Id == request.ExerciseId &&
            !e.IsArchived &&
            (e.TutorId == tutorId.Value || e.IsPublic));
        if (!exerciseAvailable)
        {
            return ServiceResult<AssignmentDto>.NotFound("Упражнение не найдено.");
        }

        var now = DateTime.UtcNow;
        var entity = new AssignmentEntity
        {
            ExerciseId = request.ExerciseId,
            TutorId = tutorId.Value,
            PupilId = request.PupilId,
            GroupId = null,
            AssignedAt = now,
            DueAt = request.DueAt,
            IsLocked = false
        };
        _db.Assignments.Add(entity);
        await _db.SaveChangesAsync();

        return ServiceResult<AssignmentDto>.Ok(new AssignmentDto(
            entity.Id,
            entity.ExerciseId,
            entity.TutorId,
            entity.GroupId,
            entity.PupilId,
            entity.AssignedAt,
            entity.DueAt,
            entity.IsLocked));
    }
}
