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
                var resolved = ResolveSentenceBuildItemValues(item);
                var entity = new SentenceBuildItemEntity
                {
                    Order = ++order,
                    Original = resolved.Original,
                    Translation = resolved.Translation
                };
                ReplaceWords(entity.Words, resolved.Words);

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
                    item.Original = resolved[order - 1].Original;
                    item.Translation = resolved[order - 1].Translation;
                    ReplaceWords(item.Words, resolved[order - 1].Words);
                },
                order =>
                {
                    var item = new SentenceBuildItemEntity
                    {
                        Order = order,
                        Original = resolved[order - 1].Original,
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

        private static (string Original, string Translation, List<(string Word, int? AnswerPosition)> Words)
            ResolveSentenceBuildItemValues(CreateSentenceBuildItemRequest item)
        {
            var translation = item.Translation.Trim();

            if (item.Words is not null)
            {
                var legacyWords = item.Words
                    .Select(w => (Word: w.Word.Trim(), w.AnswerPosition))
                    .ToList();
                var original = string.IsNullOrWhiteSpace(item.Original)
                    ? string.Join(" ", legacyWords
                        .Where(w => w.AnswerPosition.HasValue)
                        .OrderBy(w => w.AnswerPosition)
                        .Select(w => w.Word))
                    : item.Original.Trim();
                return (original, translation, legacyWords);
            }

            var originalText = (item.Original ?? string.Empty).Trim();
            var words = SplitSentenceWords(originalText)
                .Select((word, index) => (word, (int?)(index + 1)))
                .ToList();

            foreach (var extra in item.ExtraWords ?? new List<string>())
            {
                var trimmed = extra.Trim();
                if (trimmed.Length > 0)
                {
                    words.Add((trimmed, null));
                }
            }

            return (originalText, translation, words);
        }

        private static IEnumerable<string> SplitSentenceWords(string sentence) =>
            sentence.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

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
