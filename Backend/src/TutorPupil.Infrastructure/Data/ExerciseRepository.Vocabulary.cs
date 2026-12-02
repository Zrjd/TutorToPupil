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
                var values = await ResolveVocabularyItemValuesAsync(item, tutorId.Value);
                if (!values.Found)
                {
                    return ServiceResult<ExerciseDto>.NotFound(
                        $"Словарная запись с ID {item.DictionaryEntryId} не найдена или недоступна.");
                }

                exercise.VocabularyItems.Add(new VocabularyItemEntity
                {
                    Order = ++order,
                    Word = values.Word,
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
            var resolved = new (string Word, string Translation, int? ImageMediaFileId, string? ExternalImageUrl)[
                request.Items.Count];
            for (var i = 0; i < request.Items.Count; i++)
            {
                var values = await ResolveVocabularyItemValuesAsync(request.Items[i], tutorId!.Value);
                if (!values.Found)
                {
                    return ServiceResult<ExerciseDto>.NotFound(
                        $"Словарная запись с ID {request.Items[i].DictionaryEntryId} не найдена или недоступна.");
                }

                resolved[i] = (values.Word, values.Translation, values.ImageMediaFileId, values.ExternalImageUrl);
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

        private async Task<(bool Found, string Word, string Translation, int? ImageMediaFileId,
            string? ExternalImageUrl)> ResolveVocabularyItemValuesAsync(
                CreateVocabularyItemRequest item, int tutorId)
        {
            if (item.DictionaryEntryId is int entryId)
            {
                var entry = await _db.DictionaryEntries
                    .AsNoTracking()
                    .Where(d => d.Id == entryId
                        && (d.TutorId == tutorId || d.TutorId == null)
                        && !d.IsArchived)
                    .FirstOrDefaultAsync();

                return entry is null
                    ? (false, string.Empty, string.Empty, null, null)
                    : (true, entry.Word, entry.Translation, entry.ImageMediaFileId, entry.ExternalImageUrl);
            }

            return (
                true,
                item.Word!.Trim(),
                item.Translation!.Trim(),
                item.ImageMediaFileId,
                string.IsNullOrWhiteSpace(item.ExternalImageUrl) ? null : item.ExternalImageUrl.Trim());
        }
    }
}
