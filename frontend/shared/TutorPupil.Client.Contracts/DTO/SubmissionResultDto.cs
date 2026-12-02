namespace TutorPupil.Client.Contracts.DTO;

/// <summary>Сданная попытка с проверенными ответами.</summary>
/// <param name="Submission">Данные попытки.</param>
/// <param name="IsLate">Признак сдачи после срока.</param>
/// <param name="Answers">Проверенные ответы.</param>
public record SubmissionResultDto(
    SubmissionDto Submission,
    bool IsLate,
    IReadOnlyList<AnswerCheckDto> Answers);