namespace TutorPupil.Application.DTO
{
    /// <summary>Попытка выполнения задания одним учеником. Каждая новая попытка — новая запись.</summary>
    /// <param name="Id">Идентификатор попытки.</param>
    /// <param name="AssignmentId">Идентификатор выдачи.</param>
    /// <param name="PupilId">Идентификатор ученика.</param>
    /// <param name="AttemptNumber">Номер попытки, начиная с 1; ограничения нет.</param>
    /// <param name="Score">Количество верных ответов.</param>
    /// <param name="MaxScore">Общее количество заданий.</param>
    /// <param name="Status">Статус: InProgress или Submitted.</param>
    /// <param name="StartedAt">Время начала в UTC.</param>
    /// <param name="SubmittedAt">Время сдачи в UTC; пусто, пока попытка не сдана.</param>
    public record SubmissionDto(
        int Id,
        int AssignmentId,
        int PupilId,
        int AttemptNumber,
        int Score,
        int MaxScore,
        string Status,
        DateTime StartedAt,
        DateTime? SubmittedAt
    );
}
