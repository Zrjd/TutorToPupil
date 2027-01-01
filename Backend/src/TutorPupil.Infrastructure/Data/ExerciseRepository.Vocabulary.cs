using Microsoft.EntityFrameworkCore;
using TutorPupil.Application.DTO;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Services;
using TutorPupil.Application.Validators;
using TutorPupil.Infrastructure.Entities;

namespace TutorPupil.Infrastructure.Data
{
    public partial class ExerciseRepository
    {
        public async Task<ServiceResult<ExerciseDto>> CreateVocabularyAsync(
            int userId, CreateVocabularyExerciseRequest request)
        {
            var tutorId = await ResolveTutorIdAsync(userId);
            if (tutorId is null)
            {
                return ServiceResult<ExerciseDto>.Forbidden(
                    "Учётная запись не привязана к преподавателю.");
            }

            var exercise = NewExercise(tutorId.Value, ExerciseTypes.Vocabulary, request.Title);
            exercise.SourceLanguage = NormalizeLanguage(request.SourceLanguage);
            exercise.TargetLanguage = NormalizeLanguage(request.TargetLanguage);

            var order = 0;
            foreach (var item in request.Items)
            {
                var (error, values) = await ResolveVocabularyItemValuesAsync(item, tutorId.Value);
                if (error is not null)
                {
                    return error;
                }

                var entity = new VocabularyItemEntity
                {
                    Order = ++order,
                    Word = values!.Word,
                    ImageMediaFileId = values.ImageMediaFileId,
                    ExternalImageUrl = values.ExternalImageUrl
                };
                AddItemTranslations(entity.Translations, values.Translations);
                exercise.VocabularyItems.Add(entity);
            }

            var created = await SaveAsync(exercise);
            return ServiceResult<ExerciseDto>.Ok(created);
        }

        public async Task<ServiceResult<ExerciseDto>> UpdateVocabularyAsync(
            int userId, int exerciseId, CreateVocabularyExerciseRequest request)
        {
            var (error, exercise, tutorId) = await LoadEditableExerciseAsync(
                userId, exerciseId, ExerciseTypes.Vocabulary,
                "Словарное упражнение не найдено.", GetExerciseVocabularyAsync);
            if (error is not null)
            {
                return error;
            }

            var current = exercise!;
            var resolved = new ResolvedVocabularyItem[request.Items.Count];
            for (var i = 0; i < request.Items.Count; i++)
            {
                var (itemError, values) = await ResolveVocabularyItemValuesAsync(request.Items[i], tutorId!.Value);
                if (itemError is not null)
                {
                    return itemError;
                }

                resolved[i] = values!;
            }

            current.Title = request.Title.Trim();
            current.SourceLanguage = NormalizeLanguage(request.SourceLanguage);
            current.TargetLanguage = NormalizeLanguage(request.TargetLanguage);
            current.UpdatedAt = DateTime.UtcNow;

            var existing = current.VocabularyItems.OrderBy(i => i.Order).ToList();
            ReplaceItems(
                current.VocabularyItems,
                existing,
                resolved.Length,
                (item, order) =>
                {
                    item.Order = order;
                    item.Word = resolved[order - 1].Word;
                    item.ImageMediaFileId = resolved[order - 1].ImageMediaFileId;
                    item.ExternalImageUrl = resolved[order - 1].ExternalImageUrl;
                    ReplaceItemTranslations(item.Translations, resolved[order - 1].Translations);
                },
                order => CreateVocabularyItemEntity(order, resolved[order - 1]));

            await _db.SaveChangesAsync();
            return ServiceResult<ExerciseDto>.Ok(MapHeader(current));
        }

        private Task<ExerciseEntity?> GetExerciseVocabularyAsync(int tutorId, int exerciseId) =>
            _db.Exercises
                .Include(e => e.VocabularyItems)
                .ThenInclude(i => i.Translations)
                .FirstOrDefaultAsync(e => e.Id == exerciseId && e.TutorId == tutorId);

        private static VocabularyItemEntity CreateVocabularyItemEntity(int order, ResolvedVocabularyItem values)
        {
            var entity = new VocabularyItemEntity
            {
                Order = order,
                Word = values.Word,
                ImageMediaFileId = values.ImageMediaFileId,
                ExternalImageUrl = values.ExternalImageUrl
            };
            AddItemTranslations(entity.Translations, values.Translations);
            return entity;
        }

        private sealed record ResolvedVocabularyItem(
            string Word,
            List<string> Translations,
            int? ImageMediaFileId,
            string? ExternalImageUrl);

        private async Task<(ServiceResult<ExerciseDto>? Error, ResolvedVocabularyItem? Values)>
            ResolveVocabularyItemValuesAsync(
                CreateVocabularyItemRequest item, int tutorId)
        {
            string word;
            List<string> translations;
            int? imageMediaFileId;
            string? externalImageUrl;

            if (item.DictionaryEntryId is int entryId)
            {
                var entry = await _db.DictionaryEntries
                    .AsNoTracking()
                    .Include(d => d.Translations)
                    .Where(d => d.Id == entryId
                        && (d.TutorId == tutorId || d.TutorId == null)
                        && !d.IsArchived)
                    .FirstOrDefaultAsync();

                if (entry is null)
                {
                    return (ServiceResult<ExerciseDto>.NotFound(
                        $"Словарная запись с ID {entryId} не найдена или недоступна."), null);
                }

                word = entry.Word;
                translations = entry.Translations
                    .OrderBy(t => t.Ordinal)
                    .Select(t => t.Text)
                    .ToList();
                imageMediaFileId = entry.ImageMediaFileId;
                externalImageUrl = entry.ExternalImageUrl;
            }
            else
            {
                word = item.Word!.Trim();
                translations = NormalizeItemTranslations(item.Translations);
                imageMediaFileId = item.ImageMediaFileId;
                externalImageUrl = string.IsNullOrWhiteSpace(item.ExternalImageUrl)
                    ? null
                    : item.ExternalImageUrl.Trim();

                if (imageMediaFileId is int mediaFileId)
                {
                    var ownsImage = await _db.MediaFiles
                        .AsNoTracking()
                        .AnyAsync(m => m.Id == mediaFileId && m.TutorId == tutorId);
                    if (!ownsImage)
                    {
                        return (ServiceResult<ExerciseDto>.NotFound(
                            "Изображение не найдено или недоступно."), null);
                    }
                }
            }

            return (null, new ResolvedVocabularyItem(word, translations, imageMediaFileId, externalImageUrl));
        }

        private static List<string> NormalizeItemTranslations(IEnumerable<string>? translations)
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

        private static void AddItemTranslations(
            ICollection<VocabularyItemTranslationEntity> target, IEnumerable<string> translations)
        {
            var ordinal = 0;
            foreach (var text in NormalizeItemTranslations(translations))
            {
                target.Add(new VocabularyItemTranslationEntity { Text = text, Ordinal = ++ordinal });
            }
        }

        private static void ReplaceItemTranslations(
            ICollection<VocabularyItemTranslationEntity> target, IEnumerable<string> translations)
        {
            var texts = NormalizeItemTranslations(translations);
            var existing = target.OrderBy(t => t.Ordinal).ToList();
            var replaceCount = Math.Min(existing.Count, texts.Count);

            for (var i = 0; i < replaceCount; i++)
            {
                existing[i].Text = texts[i];
                existing[i].Ordinal = i + 1;
            }

            for (var i = replaceCount; i < texts.Count; i++)
            {
                target.Add(new VocabularyItemTranslationEntity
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
    }
}
