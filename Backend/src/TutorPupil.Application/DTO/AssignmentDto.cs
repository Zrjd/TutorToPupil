namespace TutorPupil.Application.DTO
{
    /// <summary>Выдача упражнения одному ученику или целой группе.</summary>
    /// <param name="Id">Идентификатор выдачи.</param>
    /// <param name="ExerciseId">Идентификатор выданного упражнения.</param>
    /// <param name="TutorId">Идентификатор преподавателя, выдавшего задание.</param>
    /// <param name="GroupId">Идентификатор группы; заполнен, если задание выдано группе.</param>
    /// <param name="PupilId">Идентификатор ученика; заполнен, если задание выдано одному ученику.</param>
    /// <param name="AssignedAt">Время выдачи в UTC.</param>
    /// <param name="DueAt">Срок сдачи в UTC; может отсутствовать.</param>
    /// <param name="IsLocked">Признак блокировки: после первой начатой попытки упражнение нельзя редактировать.</param>
    public record AssignmentDto(
        int Id,
        int ExerciseId,
        int TutorId,
        int? GroupId,
        int? PupilId,
        DateTime AssignedAt,
        DateTime? DueAt,
        bool IsLocked
    );
}
