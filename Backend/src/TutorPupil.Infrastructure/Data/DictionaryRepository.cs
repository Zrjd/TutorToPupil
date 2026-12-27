using Microsoft.EntityFrameworkCore;
using TutorPupil.Application.DTO;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Services;
using TutorPupil.Infrastructure.Entities;

namespace TutorPupil.Infrastructure.Data
{
    public class DictionaryRepository : IDictionaryService
    {
        private readonly AppDbContext _db;

        public DictionaryRepository(AppDbContext db) => _db = db;

        public async Task<ServiceResult<List<DictionaryEntryDto>>> GetAsync(
            int userId,
            string? sourceLanguage,
            string? targetLanguage,
            string? query,
            bool includeArchived)
        {
            var tutorId = await ResolveTutorIdAsync(userId);
            if (tutorId is null)
            {
                return ServiceResult<List<DictionaryEntryDto>>.Forbidden(
                    "Учётная запись не привязана к преподавателю.");
            }

            var entries = _db.DictionaryEntries
                .AsNoTracking()
                .Where(e => e.TutorId == tutorId.Value || e.TutorId == null);

            if (!includeArchived)
            {
                entries = entries.Where(e => !e.IsArchived);
            }

            if (!string.IsNullOrWhiteSpace(sourceLanguage))
            {
                var source = NormalizeLanguage(sourceLanguage);
                entries = entries.Where(e => e.SourceLanguage == source);
            }

            if (!string.IsNullOrWhiteSpace(targetLanguage))
            {
                var target = NormalizeLanguage(targetLanguage);
                entries = entries.Where(e => e.TargetLanguage == target);
            }

            if (!string.IsNullOrWhiteSpace(query))
            {
                var term = query.Trim().ToLowerInvariant();
                entries = entries.Where(e =>
                    e.Word.ToLower().Contains(term) || e.Translation.ToLower().Contains(term));
            }

            var result = await entries
                .OrderBy(e => e.Word)
                .ThenBy(e => e.Id)
                .Select(e => new DictionaryEntryDto(
                    e.Id, e.TutorId, e.SourceLanguage, e.TargetLanguage,
                    e.Word, e.Translation, e.ImageMediaFileId, e.ExternalImageUrl,
                    e.CreatedAt, e.UpdatedAt, e.IsArchived, e.TutorId == null))
                .ToListAsync();

            return ServiceResult<List<DictionaryEntryDto>>.Ok(result);
        }

        public async Task<ServiceResult<DictionaryEntryDto>> CreateAsync(
            int userId, CreateDictionaryEntryRequest request)
        {
            var tutorId = await ResolveTutorIdAsync(userId);
            if (tutorId is null)
            {
                return ServiceResult<DictionaryEntryDto>.Forbidden(
                    "Учётная запись не привязана к преподавателю.");
            }

            if (!await OwnsMediaFileAsync(tutorId.Value, request.ImageMediaFileId))
            {
                return ServiceResult<DictionaryEntryDto>.NotFound(
                    "Изображение не найдено или недоступно.");
            }

            var now = DateTime.UtcNow;
            var entity = new DictionaryEntryEntity
            {
                TutorId = tutorId.Value,
                SourceLanguage = NormalizeLanguage(request.SourceLanguage),
                TargetLanguage = NormalizeLanguage(request.TargetLanguage),
                Word = request.Word.Trim(),
                Translation = request.Translation.Trim(),
                ImageMediaFileId = request.ImageMediaFileId,
                ExternalImageUrl = CleanUrl(request.ExternalImageUrl),
                CreatedAt = now,
                UpdatedAt = now
            };

            _db.DictionaryEntries.Add(entity);
            await _db.SaveChangesAsync();

            return ServiceResult<DictionaryEntryDto>.Ok(Map(entity));
        }

        public async Task<ServiceResult<DictionaryEntryDto>> UpdateAsync(
            int userId, int id, UpdateDictionaryEntryRequest request)
        {
            var tutorId = await ResolveTutorIdAsync(userId);
            if (tutorId is null)
            {
                return ServiceResult<DictionaryEntryDto>.Forbidden(
                    "Учётная запись не привязана к преподавателю.");
            }

            var entity = await _db.DictionaryEntries.FirstOrDefaultAsync(e => e.Id == id);
            if (entity is null)
            {
                return ServiceResult<DictionaryEntryDto>.NotFound("Словарная запись не найдена.");
            }

            if (entity.TutorId != tutorId.Value)
            {
                return entity.TutorId is null
                    ? ServiceResult<DictionaryEntryDto>.Forbidden(
                        "Общая словарная запись доступна только для чтения.")
                    : ServiceResult<DictionaryEntryDto>.NotFound("Словарная запись не найдена.");
            }

            if (!await OwnsMediaFileAsync(tutorId.Value, request.ImageMediaFileId))
            {
                return ServiceResult<DictionaryEntryDto>.NotFound(
                    "Изображение не найдено или недоступно.");
            }

            entity.SourceLanguage = NormalizeLanguage(request.SourceLanguage);
            entity.TargetLanguage = NormalizeLanguage(request.TargetLanguage);
            entity.Word = request.Word.Trim();
            entity.Translation = request.Translation.Trim();
            entity.ImageMediaFileId = request.ImageMediaFileId;
            entity.ExternalImageUrl = CleanUrl(request.ExternalImageUrl);
            entity.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();

            return ServiceResult<DictionaryEntryDto>.Ok(Map(entity));
        }

        public Task<ServiceResult> ArchiveAsync(int userId, int id) => SetArchivedAsync(userId, id, true);

        public Task<ServiceResult> UnarchiveAsync(int userId, int id) => SetArchivedAsync(userId, id, false);

        private async Task<ServiceResult> SetArchivedAsync(int userId, int id, bool archived)
        {
            var tutorId = await ResolveTutorIdAsync(userId);
            if (tutorId is null)
            {
                return ServiceResult.Forbidden("Учётная запись не привязана к преподавателю.");
            }

            var entity = await _db.DictionaryEntries.FirstOrDefaultAsync(e => e.Id == id);
            if (entity is null)
            {
                return ServiceResult.NotFound("Словарная запись не найдена.");
            }

            if (entity.TutorId != tutorId.Value)
            {
                return entity.TutorId is null
                    ? ServiceResult.Forbidden("Общая словарная запись доступна только для чтения.")
                    : ServiceResult.NotFound("Словарная запись не найдена.");
            }

            if (entity.IsArchived == archived)
            {
                return ServiceResult.Conflict(
                    archived ? "Запись уже в архиве." : "Запись не в архиве.");
            }

            entity.IsArchived = archived;
            entity.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            return ServiceResult.Ok();
        }

        private async Task<int?> ResolveTutorIdAsync(int userId) =>
            await _db.Tutors
                .Where(t => t.UserId == userId)
                .Select(t => (int?)t.Id)
                .FirstOrDefaultAsync();

        private Task<bool> OwnsMediaFileAsync(int tutorId, int? mediaFileId) =>
            mediaFileId is null
                ? Task.FromResult(true)
                : _db.MediaFiles
                    .AsNoTracking()
                    .AnyAsync(m => m.Id == mediaFileId.Value && m.TutorId == tutorId);

        private static string NormalizeLanguage(string code) => code.Trim().ToLowerInvariant();

        private static string? CleanUrl(string? url) =>
            string.IsNullOrWhiteSpace(url) ? null : url.Trim();

        private static DictionaryEntryDto Map(DictionaryEntryEntity e) =>
            new(
                e.Id, e.TutorId, e.SourceLanguage, e.TargetLanguage,
                e.Word, e.Translation, e.ImageMediaFileId, e.ExternalImageUrl,
                e.CreatedAt, e.UpdatedAt, e.IsArchived, e.TutorId == null);
    }
}
