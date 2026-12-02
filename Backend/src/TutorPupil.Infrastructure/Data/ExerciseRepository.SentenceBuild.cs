using Microsoft.EntityFrameworkCore;
using TutorPupil.Application.DTO;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Services;
using TutorPupil.Infrastructure.Entities;

namespace TutorPupil.Infrastructure.Data
{
    public partial class ExerciseRepository
    {
        public async Task<ExerciseDto?> CreateSentenceBuildAsync(int userId, CreateSentenceBuildExerciseRequest request)
        {
            var tutorId = await ResolveTutorIdAsync(userId);
            if (tutorId is null)
            {
                return null;
            }

            var exercise = NewExercise(tutorId.Value, ExerciseTypes.SentenceBuild, request.Title);

            var order = 0;
            foreach (var item in request.Items)
            {
                var entity = new SentenceBuildItemEntity
                {
                    Order = ++order,
                    Translation = item.Translation.Trim()
                };

                var bankOrder = 0;
                foreach (var word in item.Words)
                {
                    entity.Words.Add(new SentenceBuildWordEntity
                    {
                        Word = word.Word.Trim(),
                        BankOrder = ++bankOrder,
                        AnswerPosition = word.AnswerPosition
                    });
                }

                exercise.SentenceBuildItems.Add(entity);
            }

            return await SaveAsync(exercise);
        }

        public async Task<ServiceResult<ExerciseDto>> UpdateSentenceBuildAsync(
            int userId, int exerciseId, CreateSentenceBuildExerciseRequest request)
        {
            var (error, exercise, _) = await LoadEditableExerciseAsync(
                userId, exerciseId, ExerciseTypes.SentenceBuild,
                "Упражнение на сборку предложения не найдено.", GetExerciseSentenceAsync);
            if (error is not null)
            {
                return error;
            }

            var current = exercise!;
            var resolved = request.Items
                .Select(ResolveSentenceBuildItemValues)
                .ToList();

            current.Title = request.Title.Trim();
            current.UpdatedAt = DateTime.UtcNow;

            var existing = current.SentenceBuildItems.OrderBy(i => i.Order).ToList();
            ReplaceItems(
                current.SentenceBuildItems,
                existing,
                resolved.Count,
                (item, order) =>
                {
                    item.Order = order;
                    item.Translation = resolved[order - 1].Translation;
                    ReplaceWords(item.Words, resolved[order - 1].Words);
                },
                order =>
                {
                    var item = new SentenceBuildItemEntity
                    {
                        Order = order,
                        Translation = resolved[order - 1].Translation
                    };
                    ReplaceWords(item.Words, resolved[order - 1].Words);
                    return item;
                });

            await _db.SaveChangesAsync();
            return ServiceResult<ExerciseDto>.Ok(MapHeader(current));
        }

        private Task<ExerciseEntity?> GetExerciseSentenceAsync(int tutorId, int exerciseId) =>
            _db.Exercises
                .Include(e => e.SentenceBuildItems)
                    .ThenInclude(i => i.Words)
                .FirstOrDefaultAsync(e => e.Id == exerciseId && e.TutorId == tutorId);

        private static (string Translation, List<(string Word, int? AnswerPosition)> Words)
            ResolveSentenceBuildItemValues(CreateSentenceBuildItemRequest item) =>
            (item.Translation.Trim(), item.Words
                .Select(w => (w.Word.Trim(), w.AnswerPosition))
                .ToList());

        private static void ReplaceWords(
            ICollection<SentenceBuildWordEntity> words,
            List<(string Word, int? AnswerPosition)> resolved)
        {
            words.Clear();

            var bankOrder = 0;
            foreach (var word in resolved)
            {
                words.Add(new SentenceBuildWordEntity
                {
                    Word = word.Word,
                    BankOrder = ++bankOrder,
                    AnswerPosition = word.AnswerPosition
                });
            }
        }
    }
}
