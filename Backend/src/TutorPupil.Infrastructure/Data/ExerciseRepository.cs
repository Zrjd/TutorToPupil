using Microsoft.EntityFrameworkCore;
using TutorPupil.Application.DTO;
using TutorPupil.Application.Services;
using TutorPupil.Infrastructure.Entities;

namespace TutorPupil.Infrastructure.Data
{
    public partial class ExerciseRepository : IExerciseService
    {
        private const int CurrentSchemaVersion = 1;

        private readonly AppDbContext _db;

        public ExerciseRepository(AppDbContext db) => _db = db;

        public async Task<List<ExerciseDto>> GetByUserIdAsync(int userId, string? type, bool includeArchived)
        {
            var query = _db.Exercises
                .AsNoTracking()
                .Where(e => e.Tutor.UserId == userId);

            if (!string.IsNullOrWhiteSpace(type))
            {
                query = query.Where(e => e.Type == type);
            }

            if (!includeArchived)
            {
                query = query.Where(e => !e.IsArchived);
            }

            return await query
                .OrderByDescending(e => e.CreatedAt)
                .Select(e => new ExerciseDto(
                        e.Id, e.TutorId, e.Type, e.SchemaVersion, e.Title, e.CreatedAt, e.UpdatedAt, e.IsArchived,
                        e.SourceLanguage, e.TargetLanguage, e.IsPublic))
                .ToListAsync();
        }

        public async Task<ExerciseDetailDto?> GetDetailAsync(int userId, int exerciseId)
        {
            var exercise = await _db.Exercises
                .AsNoTracking()
                .Where(e => e.Id == exerciseId && e.Tutor.UserId == userId)
                .Select(e => new ExerciseDto(
                        e.Id, e.TutorId, e.Type, e.SchemaVersion, e.Title, e.CreatedAt, e.UpdatedAt, e.IsArchived,
                        e.SourceLanguage, e.TargetLanguage, e.IsPublic))
                .FirstOrDefaultAsync();

            if (exercise is null)
            {
                return null;
            }

            return await ExerciseContentMapper.MapDetailAsync(_db, exerciseId, exercise);
        }

        public async Task<List<ExerciseDto>> GetPublicAsync(string? type, string? query)
        {
            var exercises = _db.Exercises
                .AsNoTracking()
                .Where(e => e.IsPublic && !e.IsArchived);

            if (!string.IsNullOrWhiteSpace(type))
            {
                exercises = exercises.Where(e => e.Type == type);
            }

            if (!string.IsNullOrWhiteSpace(query))
            {
                var term = query.Trim().ToLower();
                exercises = exercises.Where(e => e.Title.ToLower().Contains(term));
            }

            return await exercises
                .OrderByDescending(e => e.UpdatedAt)
                .Select(e => new ExerciseDto(
                        e.Id, e.TutorId, e.Type, e.SchemaVersion, e.Title, e.CreatedAt, e.UpdatedAt, e.IsArchived,
                        e.SourceLanguage, e.TargetLanguage, e.IsPublic))
                .ToListAsync();
        }

        public async Task<ExerciseDetailDto?> GetPublicDetailAsync(int exerciseId)
        {
            var exercise = await _db.Exercises
                .AsNoTracking()
                .Where(e => e.Id == exerciseId && e.IsPublic && !e.IsArchived)
                .Select(e => new ExerciseDto(
                        e.Id, e.TutorId, e.Type, e.SchemaVersion, e.Title, e.CreatedAt, e.UpdatedAt, e.IsArchived,
                        e.SourceLanguage, e.TargetLanguage, e.IsPublic))
                .FirstOrDefaultAsync();

            if (exercise is null)
            {
                return null;
            }

            return await ExerciseContentMapper.MapDetailAsync(_db, exerciseId, exercise);
        }

        /// <inheritdoc />
        public Task<ServiceResult> ArchiveAsync(int userId, int exerciseId) =>
            SetArchivedAsync(userId, exerciseId, true);

        /// <inheritdoc />
        public Task<ServiceResult> UnarchiveAsync(int userId, int exerciseId) =>
            SetArchivedAsync(userId, exerciseId, false);

        private async Task<ServiceResult> SetArchivedAsync(
            int userId, int exerciseId, bool archived)
        {
            var tutorId = await ResolveTutorIdAsync(userId);
            if (tutorId is null)
            {
                return ServiceResult.Forbidden(
                    "Учётная запись не привязана к преподавателю.");
            }

            var exercise = await _db.Exercises
                .FirstOrDefaultAsync(e => e.Id == exerciseId && e.TutorId == tutorId.Value);
            if (exercise is null)
            {
                return ServiceResult.NotFound("Упражнение не найдено.");
            }

            if (exercise.IsArchived == archived)
            {
                return ServiceResult.Conflict(
                    archived ? "Упражнение уже в архиве." : "Упражнение не в архиве.");
            }

            exercise.IsArchived = archived;
            if (archived)
            {
                exercise.IsPublic = false;
            }

            exercise.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            return ServiceResult.Ok();
        }

        /// <inheritdoc />
        public Task<ServiceResult> PublishAsync(int userId, int exerciseId) =>
            SetPublicAsync(userId, exerciseId, true);

        /// <inheritdoc />
        public Task<ServiceResult> UnpublishAsync(int userId, int exerciseId) =>
            SetPublicAsync(userId, exerciseId, false);

        private async Task<ServiceResult> SetPublicAsync(
            int userId, int exerciseId, bool isPublic)
        {
            var tutorId = await ResolveTutorIdAsync(userId);
            if (tutorId is null)
            {
                return ServiceResult.Forbidden(
                    "Учётная запись не привязана к преподавателю.");
            }

            var exercise = await _db.Exercises
                .FirstOrDefaultAsync(e => e.Id == exerciseId && e.TutorId == tutorId.Value);
            if (exercise is null)
            {
                return ServiceResult.NotFound("Упражнение не найдено.");
            }

            if (isPublic && exercise.IsArchived)
            {
                return ServiceResult.Conflict("Архивное упражнение нельзя сделать общедоступным.");
            }

            if (exercise.IsPublic == isPublic)
            {
                return ServiceResult.Conflict(
                    isPublic ? "Упражнение уже общедоступно." : "Упражнение не является общедоступным.");
            }

            exercise.IsPublic = isPublic;
            exercise.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            return ServiceResult.Ok();
        }

        private async Task<int?> ResolveTutorIdAsync(int userId) =>
            await _db.Tutors
                .Where(t => t.UserId == userId)
                .Select(t => (int?)t.Id)
                .FirstOrDefaultAsync();

        private async Task<(ServiceResult<ExerciseDto>? Error, ExerciseEntity? Exercise, int? TutorId)>
            LoadEditableExerciseAsync(
                int userId,
                int exerciseId,
                string expectedType,
                string notFoundDetail,
                Func<int, int, Task<ExerciseEntity?>> loader)
        {
            var tutorId = await ResolveTutorIdAsync(userId);
            if (tutorId is null)
            {
                return (ServiceResult<ExerciseDto>.Forbidden(
                    "Учётная запись не привязана к преподавателю."), null, null);
            }

            var exercise = await loader(tutorId.Value, exerciseId);
            if (exercise is null || exercise.Type != expectedType)
            {
                return (ServiceResult<ExerciseDto>.NotFound(notFoundDetail), null, tutorId);
            }

            var isLocked = await _db.Assignments
                .AsNoTracking()
                .AnyAsync(a => a.ExerciseId == exerciseId && a.IsLocked);
            if (isLocked)
            {
                return (ServiceResult<ExerciseDto>.Conflict(
                    "Нельзя изменить упражнение после начала попытки."), null, tutorId);
            }

            return (null, exercise, tutorId);
        }

        private static void ReplaceItems<T>(
            ICollection<T> items,
            IReadOnlyList<T> existing,
            int desiredCount,
            Action<T, int> updateExisting,
            Func<int, T> createNew)
        {
            var replaceCount = Math.Min(existing.Count, desiredCount);

            for (var i = 0; i < replaceCount; i++)
            {
                updateExisting(existing[i], i + 1);
            }

            for (var i = replaceCount; i < desiredCount; i++)
            {
                items.Add(createNew(i + 1));
            }

            for (var i = replaceCount; i < existing.Count; i++)
            {
                items.Remove(existing[i]);
            }
        }

        private static string? NormalizeLanguage(string? code) =>
            string.IsNullOrWhiteSpace(code) ? null : code.Trim().ToLowerInvariant();

        private static ExerciseEntity NewExercise(int tutorId, string type, string title)
        {
            var now = DateTime.UtcNow;

            return new ExerciseEntity
            {
                TutorId = tutorId,
                Type = type,
                SchemaVersion = CurrentSchemaVersion,
                Title = title.Trim(),
                CreatedAt = now,
                UpdatedAt = now
            };
        }

        private async Task<ExerciseDto> SaveAsync(ExerciseEntity exercise)
        {
            _db.Exercises.Add(exercise);
            await _db.SaveChangesAsync();

            return MapHeader(exercise);
        }

        private static ExerciseDto MapHeader(ExerciseEntity e) =>
            new(e.Id, e.TutorId, e.Type, e.SchemaVersion, e.Title, e.CreatedAt, e.UpdatedAt, e.IsArchived,
                e.SourceLanguage, e.TargetLanguage, e.IsPublic);
    }
}
