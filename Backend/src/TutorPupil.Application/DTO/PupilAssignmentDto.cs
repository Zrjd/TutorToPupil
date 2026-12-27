namespace TutorPupil.Application.DTO
{
    /// <summary>Выдача упражнения в списке ученика.</summary>
    /// <param name="AssignmentId">Идентификатор выдачи.</param>
    /// <param name="ExerciseId">Идентификатор упражнения.</param>
    /// <param name="ExerciseTitle">Название упражнения.</param>
    /// <param name="ExerciseType">Тип упражнения: Vocabulary, GapFill, SentenceBuild.</param>
    /// <param name="SchemaVersion">Версия схемы упражнения; неизвестная версия требует обновления приложения.</param>
    /// <param name="AssignedAt">Время выдачи в UTC.</param>
    /// <param name="DueAt">Срок сдачи в UTC; может отсутствовать.</param>
    /// <param name="IsLocked">Признак блокировки правки упражнения; не мешает новой попытке.</param>
    /// <param name="AttemptCount">Сколько попыток уже сделал ученик.</param>
    /// <param name="BestScore">Лучший балл среди сданных попыток; пусто, если попыток нет.</param>
    /// <param name="MaxScore">Максимальный балл упражнения.</param>
    /// <param name="LastSubmittedAt">Время последней сдачи в UTC; пусто, если сдач не было.</param>
    /// <param name="IsSelfAssigned">Признак самостоятельной выдачи из общедоступного каталога.</param>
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
        bool IsSelfAssigned
    );

    /// <summary>Выдача упражнения с содержимым для выполнения.</summary>
    /// <param name="Assignment">Данные выдачи.</param>
    /// <param name="Exercise">Упражнение с содержимым своего типа.</param>
    public record PupilAssignmentDetailDto(
        AssignmentDto Assignment,
        ExerciseDetailDto Exercise
    );

    /// <summary>Результат проверки одного ответа.</summary>
    /// <param name="TargetId">Идентификатор проверенной единицы: слово, пропуск или предложение.</param>
    /// <param name="Given">Ответ ученика в текстовом виде.</param>
    /// <param name="IsCorrect">Признак верного ответа.</param>
    public record AnswerCheckDto(
        int TargetId,
        string Given,
        bool IsCorrect
    );

    /// <summary>Сданная попытка с проверенными ответами.</summary>
    /// <param name="Submission">Данные попытки.</param>
    /// <param name="IsLate">Признак сдачи после срока; сдача после срока разрешена.</param>
    /// <param name="Answers">Проверенные ответы.</param>
    public record SubmissionResultDto(
        SubmissionDto Submission,
        bool IsLate,
        IReadOnlyList<AnswerCheckDto> Answers
    );
}
