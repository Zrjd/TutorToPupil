namespace TutorPupil.Client.Contracts.DTO;

/// <summary>Результат пробного теста упражнения без сохранения попытки.</summary>
/// <param name="Score">Количество верных ответов.</param>
/// <param name="MaxScore">Максимальный балл упражнения.</param>
/// <param name="Answers">Проверенные ответы.</param>
public record ExerciseTestResultDto(
    int Score,
    int MaxScore,
    IReadOnlyList<AnswerCheckDto> Answers);
