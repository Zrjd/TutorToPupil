using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TutorPupil.Application.DTO;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Services;
using TutorPupil.Infrastructure.Entities;

namespace TutorPupil.Infrastructure.Data
{
    public partial class ExerciseRepository
    {
        public async Task<ExerciseDto?> CreateGapFillAsync(int userId, CreateGapFillExerciseRequest request)
        {
            var tutorId = await ResolveTutorIdAsync(userId);
            if (tutorId is null)
            {
                return null;
            }

            var exercise = NewExercise(tutorId.Value, ExerciseTypes.GapFill, request.Title);

            var order = 0;
            foreach (var item in request.Items)
            {
                var entity = new GapFillItemEntity
                {
                    Order = ++order,
                    Text = item.Text.Trim(),
                    Distractors = SerializeDistractors(item.Distractors)
                };

                var position = 0;
                foreach (var blank in item.Blanks)
                {
                    entity.Blanks.Add(new GapFillBlankEntity
                    {
                        Position = ++position,
                        AcceptedAnswers = SerializeAcceptedAnswers(blank.AcceptedAnswers)
                    });
                }

                exercise.GapFillItems.Add(entity);
            }

            return await SaveAsync(exercise);
        }

        public async Task<ServiceResult<ExerciseDto>> UpdateGapFillAsync(
            int userId, int exerciseId, CreateGapFillExerciseRequest request)
        {
            var (error, exercise, _) = await LoadEditableExerciseAsync(
                userId, exerciseId, ExerciseTypes.GapFill,
                "Упражнение с пропусками не найдено.", GetExerciseGapsAsync);
            if (error is not null)
            {
                return error;
            }

            var current = exercise!;
            var resolved = request.Items
                .Select(ResolveGapFillItemValues)
                .ToList();

            current.Title = request.Title.Trim();
            current.UpdatedAt = DateTime.UtcNow;

            var existing = current.GapFillItems.OrderBy(i => i.Order).ToList();
            ReplaceItems(
                current.GapFillItems,
                existing,
                resolved.Count,
                (item, order) =>
                {
                    item.Order = order;
                    item.Text = resolved[order - 1].Text;
                    item.Distractors = resolved[order - 1].DistractorsJson;
                    ReplaceBlanks(item.Blanks, resolved[order - 1].AcceptedAnswersJson);
                },
                order =>
                {
                    var item = new GapFillItemEntity
                    {
                        Order = order,
                        Text = resolved[order - 1].Text,
                        Distractors = resolved[order - 1].DistractorsJson
                    };
                    ReplaceBlanks(item.Blanks, resolved[order - 1].AcceptedAnswersJson);
                    return item;
                });

            await _db.SaveChangesAsync();
            return ServiceResult<ExerciseDto>.Ok(MapHeader(current));
        }

        private Task<ExerciseEntity?> GetExerciseGapsAsync(int tutorId, int exerciseId) =>
            _db.Exercises
                .Include(e => e.GapFillItems)
                    .ThenInclude(i => i.Blanks)
                .FirstOrDefaultAsync(e => e.Id == exerciseId && e.TutorId == tutorId);

        private static (string Text, List<string> AcceptedAnswersJson, string DistractorsJson) ResolveGapFillItemValues(
            CreateGapFillItemRequest item) =>
            (item.Text.Trim(),
             item.Blanks
                 .Select(b => SerializeAcceptedAnswers(b.AcceptedAnswers))
                 .ToList(),
             SerializeDistractors(item.Distractors));

        private static string SerializeAcceptedAnswers(IEnumerable<string> answers) =>
            JsonSerializer.Serialize(answers.Select(a => a.Trim()));

        private static string SerializeDistractors(IEnumerable<string>? distractors) =>
            JsonSerializer.Serialize((distractors ?? Enumerable.Empty<string>()).Select(d => d.Trim()));

        private static void ReplaceBlanks(
            ICollection<GapFillBlankEntity> blanks, List<string> acceptedAnswersJson)
        {
            blanks.Clear();

            var position = 0;
            foreach (var answers in acceptedAnswersJson)
            {
                blanks.Add(new GapFillBlankEntity
                {
                    Position = ++position,
                    AcceptedAnswers = answers
                });
            }
        }
    }
}
