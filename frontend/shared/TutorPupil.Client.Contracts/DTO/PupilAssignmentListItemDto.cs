namespace TutorPupil.Client.Contracts.DTO;

/// <summary>Выдача упражнения в списке ученика.</summary>
/// <param name="AssignmentId">Идентификатор выдачи.</param>
/// <param name="ExerciseId">Идентификатор упражнения.</param>
/// <param name="ExerciseTitle">Название упражнения.</param>
/// <param name="ExerciseType">Тип упражнения: Vocabulary, GapFill, SentenceBuild.</param>
/// <param name="SchemaVersion">Версия схемы упражнения.</param>
/// <param name="AssignedAt">Время выдачи в UTC.</param>
/// <param name="DueAt">Срок сдачи в UTC.</param>
/// <param name="IsLocked">Признак блокировки правки упражнения.</param>
/// <param name="AttemptCount">Количество попыток.</param>
/// <param name="BestScore">Лучший балл.</param>
/// <param name="MaxScore">Максимальный балл.</param>
/// <param name="LastSubmittedAt">Время последней сдачи в UTC.</param>
public record PupilAssignmentListItemDto(
    int AssignmentId,
    int ExerciseId,
    string ExerciseTitle,
    string ExerciseType,
    int SchemaVersion,
    DateTime AssignedAt,
    DateTime? DueAt,
    bool IsLocked,
    int AttemptCount,
    int? BestScore,
    int MaxScore,
    DateTime? LastSubmittedAt,
    bool IsSelfAssigned);