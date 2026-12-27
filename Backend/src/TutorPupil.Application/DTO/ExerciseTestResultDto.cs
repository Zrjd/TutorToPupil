namespace TutorPupil.Application.DTO
{
    /// <summary>Результат пробного теста упражнения репетитором без сохранения попытки.</summary>
    /// <param name="Score">Количество верных ответов.</param>
    /// <param name="MaxScore">Максимальный балл упражнения.</param>
    /// <param name="Answers">Проверенные ответы в порядке запроса.</param>
    public record ExerciseTestResultDto(
        int Score,
        int MaxScore,
        IReadOnlyList<AnswerCheckDto> Answers
    );
}
