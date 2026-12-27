using Microsoft.EntityFrameworkCore;
using TutorPupil.Application.DTO;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Services;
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

                exercise.VocabularyItems.Add(new VocabularyItemEntity
                {
                    Order = ++order,
                    Word = values!.Word,
                    Translation = values.Translation,
                    ImageMediaFileId = values.ImageMediaFileId,
                    ExternalImageUrl = values.ExternalImageUrl
                });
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
                    item.Translation = resolved[order - 1].Translation;
                    item.ImageMediaFileId = resolved[order - 1].ImageMediaFileId;
                    item.ExternalImageUrl = resolved[order - 1].ExternalImageUrl;
                },
                order => new VocabularyItemEntity
                {
                    Order = order,
                    Word = resolved[order - 1].Word,
                    Translation = resolved[order - 1].Translation,
                    ImageMediaFileId = resolved[order - 1].ImageMediaFileId,
                    ExternalImageUrl = resolved[order - 1].ExternalImageUrl
                });

            await _db.SaveChangesAsync();
            return ServiceResult<ExerciseDto>.Ok(MapHeader(current));
        }

        private Task<ExerciseEntity?> GetExerciseVocabularyAsync(int tutorId, int exerciseId) =>
            _db.Exercises
                .Include(e => e.VocabularyItems)
                .FirstOrDefaultAsync(e => e.Id == exerciseId && e.TutorId == tutorId);

        private sealed record ResolvedVocabularyItem(
            string Word,
            string Translation,
            int? ImageMediaFileId,
            string? ExternalImageUrl);

        private async Task<(ServiceResult<ExerciseDto>? Error, ResolvedVocabularyItem? Values)>
            ResolveVocabularyItemValuesAsync(
                CreateVocabularyItemRequest item, int tutorId)
        {
            string word;
            string translation;
            int? imageMediaFileId;
            string? externalImageUrl;

            if (item.DictionaryEntryId is int entryId)
            {
                var entry = await _db.DictionaryEntries
                    .AsNoTracking()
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
                translation = entry.Translation;
                imageMediaFileId = entry.ImageMediaFileId;
                externalImageUrl = entry.ExternalImageUrl;
            }
            else
            {
                word = item.Word!.Trim();
                translation = item.Translation!.Trim();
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

            return (null, new ResolvedVocabularyItem(word, translation, imageMediaFileId, externalImageUrl));
        }
    }
}
