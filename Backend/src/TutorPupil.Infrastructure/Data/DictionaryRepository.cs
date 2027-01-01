using Microsoft.EntityFrameworkCore;
using TutorPupil.Application.DTO;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Services;
using TutorPupil.Application.Validators;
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
            bool includeArchived,
            string? scope = null,
            int? limit = null)
        {
            var tutorId = await ResolveTutorIdAsync(userId);
            if (tutorId is null)
            {
                return ServiceResult<List<DictionaryEntryDto>>.Forbidden(
                    "Учётная запись не привязана к преподавателю.");
            }

            var normalizedScope = string.IsNullOrWhiteSpace(scope)
                ? "all"
                : scope.Trim().ToLowerInvariant();

            if (normalizedScope is not ("all" or "shared" or "personal"))
            {
                return ServiceResult<List<DictionaryEntryDto>>.Conflict("Неизвестный источник поиска.");
            }

            IQueryable<DictionaryEntryEntity> entries = _db.DictionaryEntries
                .AsNoTracking()
                .Include(e => e.Translations);

            entries = normalizedScope switch
            {
                "shared" => entries.Where(e => e.TutorId == null),
                "personal" => entries.Where(e => e.TutorId == tutorId.Value),
                _ => entries.Where(e => e.TutorId == tutorId.Value || e.TutorId == null)
            };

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
                    e.Word.ToLower().Contains(term)
                    || e.Translations.Any(t => t.Text.ToLower().Contains(term)));
            }

            entries = entries
                .OrderBy(e => e.Word)
                .ThenBy(e => e.Id);

            if (limit is int requestedLimit)
            {
                var capped = Math.Clamp(requestedLimit, 1, 200);
                entries = entries.Take(capped);
            }

            var entities = await entries.ToListAsync();
            var result = entities.Select(Map).ToList();

            return ServiceResult<List<DictionaryEntryDto>>.Ok(result);
        }

        public async Task<ServiceResult<DictionaryEntryDto>> GetByIdAsync(int userId, int id)
        {
            var tutorId = await ResolveTutorIdAsync(userId);
            if (tutorId is null)
            {
                return ServiceResult<DictionaryEntryDto>.Forbidden(
                    "Аккаунт пока не привязан к преподавателю.");
            }

            var entity = await _db.DictionaryEntries
                .AsNoTracking()
                .Include(e => e.Translations)
                .FirstOrDefaultAsync(e => e.Id == id);
            if (entity is null)
            {
                return ServiceResult<DictionaryEntryDto>.NotFound("Словарная запись не найдена.");
            }

            if (entity.TutorId is not null && entity.TutorId != tutorId.Value)
            {
                return ServiceResult<DictionaryEntryDto>.NotFound("Словарная запись не найдена.");
            }

            return ServiceResult<DictionaryEntryDto>.Ok(Map(entity));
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
                ImageMediaFileId = request.ImageMediaFileId,
                ExternalImageUrl = CleanUrl(request.ExternalImageUrl),
                CreatedAt = now,
                UpdatedAt = now
            };
            AddTranslations(entity.Translations, request.Translations);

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

            var entity = await _db.DictionaryEntries
                .Include(e => e.Translations)
                .FirstOrDefaultAsync(e => e.Id == id);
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
            entity.ImageMediaFileId = request.ImageMediaFileId;
            entity.ExternalImageUrl = CleanUrl(request.ExternalImageUrl);
            entity.UpdatedAt = DateTime.UtcNow;
            ReplaceTranslations(entity.Translations, request.Translations);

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

        private static List<string> NormalizeTranslations(IEnumerable<string>? translations)
        {
            var result = new List<string>();
            if (translations is null)
            {
                return result;
            }

            foreach (var variant in translations)
            {
                if (string.IsNullOrWhiteSpace(variant))
                {
                    continue;
                }

                var trimmed = variant.Trim();
                if (trimmed.Length > TranslationsRules.MaxLength)
                {
                    trimmed = trimmed[..TranslationsRules.MaxLength];
                }

                if (!result.Contains(trimmed, StringComparer.OrdinalIgnoreCase))
                {
                    result.Add(trimmed);
                }
            }

            return result;
        }

        private static void AddTranslations(
            ICollection<DictionaryEntryTranslationEntity> target, IEnumerable<string>? translations)
        {
            var ordinal = 0;
            foreach (var text in NormalizeTranslations(translations))
            {
                target.Add(new DictionaryEntryTranslationEntity { Text = text, Ordinal = ++ordinal });
            }
        }

        private static void ReplaceTranslations(
            ICollection<DictionaryEntryTranslationEntity> target, IEnumerable<string>? translations)
        {
            var texts = NormalizeTranslations(translations);
            var existing = target.OrderBy(t => t.Ordinal).ToList();
            var replaceCount = Math.Min(existing.Count, texts.Count);

            for (var i = 0; i < replaceCount; i++)
            {
                existing[i].Text = texts[i];
                existing[i].Ordinal = i + 1;
            }

            for (var i = replaceCount; i < texts.Count; i++)
            {
                target.Add(new DictionaryEntryTranslationEntity
                {
                    Text = texts[i],
                    Ordinal = i + 1
                });
            }

            for (var i = replaceCount; i < existing.Count; i++)
            {
                target.Remove(existing[i]);
            }
        }

        private static DictionaryEntryDto Map(DictionaryEntryEntity e) =>
            new(
                e.Id, e.TutorId, e.SourceLanguage, e.TargetLanguage,
                e.Word,
                e.Translations.OrderBy(t => t.Ordinal).Select(t => t.Text).ToList(),
                e.ImageMediaFileId, e.ExternalImageUrl,
                e.CreatedAt, e.UpdatedAt, e.IsArchived, e.TutorId == null);
    }
}
