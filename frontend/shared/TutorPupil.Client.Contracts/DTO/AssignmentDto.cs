namespace TutorPupil.Client.Contracts.DTO;

/// <summary>Выдача упражнения одному ученику или целой группе.</summary>
/// <param name="Id">Идентификатор выдачи.</param>
/// <param name="ExerciseId">Идентификатор выданного упражнения.</param>
/// <param name="TutorId">Идентификатор преподавателя.</param>
/// <param name="GroupId">Идентификатор группы.</param>
/// <param name="PupilId">Идентификатор ученика.</param>
/// <param name="AssignedAt">Время выдачи в UTC.</param>
/// <param name="DueAt">Срок сдачи в UTC.</param>
/// <param name="IsLocked">Признак блокировки.</param>
public record AssignmentDto(
    int Id,
    int ExerciseId,
    int TutorId,
    int? GroupId,
    int? PupilId,
    DateTime AssignedAt,
    DateTime? DueAt,
    bool IsLocked);