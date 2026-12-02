namespace TutorPupil.Client.Contracts.DTO;

/// <summary>Выдача упражнения с содержимым для выполнения.</summary>
/// <param name="Assignment">Данные выдачи.</param>
/// <param name="Exercise">Упражнение с содержимым своего типа.</param>
public record PupilAssignmentDetailDto(
    AssignmentDto Assignment,
    ExerciseDetailDto Exercise);