using System.Text.Json;
using TutorPupil.Application.DTO;
using TutorPupil.Application.Requests;

namespace TutorPupil.Application.Services
{
    /// <summary>Результат проверки ответов без привязки к попытке.</summary>
    /// <param name="Score">Количество верных ответов.</param>
    /// <param name="MaxScore">Максимальный балл упражнения.</param>
    /// <param name="Answers">Проверенные ответы в порядке запроса.</param>
    public sealed record ExerciseGrade(int Score, int MaxScore, IReadOnlyList<AnswerCheckDto> Answers);

    /// <summary>Общая проверка ответов для сдачи попытки учеником и пробного теста репетитора.</summary>
    public static class ExerciseAnswerGrader
    {
        public static ServiceResult<ExerciseGrade> GradeVocabulary(
            ExerciseDetailDto exercise,
            SubmitVocabularyRequest request)
        {
            var items = exercise.VocabularyItems ?? Array.Empty<VocabularyItemDto>();
            var itemIds = request.Answers.Select(a => a.ItemId).ToList();
            if (itemIds.Count != itemIds.Distinct().Count())
            {
                return ServiceResult<ExerciseGrade>.Conflict("Одно слово указано несколько раз.");
            }

            var byId = items.ToDictionary(i => i.Id);
            if (itemIds.Any(id => !byId.ContainsKey(id)))
            {
                return ServiceResult<ExerciseGrade>.Conflict("Ответ относится к другому упражнению.");
            }

            var checks = new List<AnswerCheckDto>(request.Answers.Count);
            foreach (var answer in request.Answers)
            {
                var given = answer.GivenText.Trim();
                var correct = byId[answer.ItemId].Translations.Any(t =>
                    string.Equals(given, t.Trim(), StringComparison.OrdinalIgnoreCase));
                checks.Add(new AnswerCheckDto(answer.ItemId, given, correct));
            }

            return ServiceResult<ExerciseGrade>.Ok(
                new ExerciseGrade(checks.Count(c => c.IsCorrect), items.Count, checks));
        }

        public static ServiceResult<ExerciseGrade> GradeGapFill(
            ExerciseDetailDto exercise,
            SubmitGapFillRequest request)
        {
            var blanks = exercise.GapFillBlanks ?? Array.Empty<GapFillBlankDto>();
            var blankIds = request.Answers.Select(a => a.BlankId).ToList();
            if (blankIds.Count != blankIds.Distinct().Count())
            {
                return ServiceResult<ExerciseGrade>.Conflict("Один пропуск указан несколько раз.");
            }

            var byId = blanks.ToDictionary(b => b.Id);
            if (blankIds.Any(id => !byId.ContainsKey(id)))
            {
                return ServiceResult<ExerciseGrade>.Conflict("Ответ относится к другому упражнению.");
            }

            var checks = new List<AnswerCheckDto>(request.Answers.Count);
            foreach (var answer in request.Answers)
            {
                var given = answer.GivenText.Trim();
                var accepted = ParseAcceptedAnswers(byId[answer.BlankId].AcceptedAnswers);
                var correct = accepted.Any(a =>
                    string.Equals(given, a.Trim(), StringComparison.OrdinalIgnoreCase));
                checks.Add(new AnswerCheckDto(answer.BlankId, given, correct));
            }

            return ServiceResult<ExerciseGrade>.Ok(
                new ExerciseGrade(checks.Count(c => c.IsCorrect), blanks.Count, checks));
        }

        public static ServiceResult<ExerciseGrade> GradeSentenceBuild(
            ExerciseDetailDto exercise,
            SubmitSentenceBuildRequest request)
        {
            var items = exercise.SentenceBuildItems ?? Array.Empty<SentenceBuildItemDto>();
            var words = exercise.SentenceBuildWords ?? Array.Empty<SentenceBuildWordDto>();
            var itemIds = request.Answers.Select(a => a.ItemId).ToList();
            if (itemIds.Count != itemIds.Distinct().Count())
            {
                return ServiceResult<ExerciseGrade>.Conflict("Одно предложение указано несколько раз.");
            }

            var itemsById = items.ToDictionary(i => i.Id);
            if (itemIds.Any(id => !itemsById.ContainsKey(id)))
            {
                return ServiceResult<ExerciseGrade>.Conflict("Ответ относится к другому упражнению.");
            }

            var checks = new List<AnswerCheckDto>(request.Answers.Count);
            foreach (var answer in request.Answers)
            {
                var selected = answer.SelectedWordIds ?? new List<int>();
                if (selected.Count != selected.Distinct().Count())
                {
                    return ServiceResult<ExerciseGrade>.Conflict("Слово выбрано несколько раз.");
                }

                var itemWords = words.Where(w => w.ItemId == answer.ItemId).ToList();
                var wordsById = itemWords.ToDictionary(w => w.Id);
                if (selected.Any(id => !wordsById.ContainsKey(id)))
                {
                    return ServiceResult<ExerciseGrade>.Conflict("Выбранное слово не относится к предложению.");
                }

                var correctOrder = itemWords
                    .Where(w => w.AnswerPosition.HasValue)
                    .OrderBy(w => w.AnswerPosition!.Value)
                    .Select(w => w.Id)
                    .ToList();
                var correct = selected.SequenceEqual(correctOrder);
                var given = string.Join(" ", selected.Select(id => wordsById[id].Word));
                checks.Add(new AnswerCheckDto(answer.ItemId, given, correct));
            }

            return ServiceResult<ExerciseGrade>.Ok(
                new ExerciseGrade(checks.Count(c => c.IsCorrect), items.Count, checks));
        }

        private static List<string> ParseAcceptedAnswers(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return new List<string>();
            }

            try
            {
                return JsonSerializer.Deserialize<List<string>>(json) ?? new List<string>();
            }
            catch (JsonException)
            {
                return new List<string>();
            }
        }
    }
}
