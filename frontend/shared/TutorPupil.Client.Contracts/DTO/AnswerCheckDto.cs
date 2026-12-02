namespace TutorPupil.Client.Contracts.DTO;

/// <summary>Результат проверки одного ответа.</summary>
/// <param name="TargetId">Идентификатор проверенной единицы.</param>
/// <param name="Given">Ответ ученика в текстовом виде.</param>
/// <param name="IsCorrect">Признак верного ответа.</param>
public record AnswerCheckDto(
    int TargetId,
    string Given,
    bool IsCorrect);