namespace TutorPupil.Application.DTO;

/// <summary>Результат взятия общедоступного упражнения учеником.</summary>
/// <param name="Assignment">Созданная или существующая самостоятельная выдача.</param>
/// <param name="Created">True, если выдача создана этим вызовом.</param>
public record TakePublicAssignmentDto(AssignmentDto Assignment, bool Created);
