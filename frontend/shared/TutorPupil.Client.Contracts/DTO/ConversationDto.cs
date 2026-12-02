namespace TutorPupil.Client.Contracts.DTO;

/// <summary>Диалог: личный между двумя участниками или общий чат группы.</summary>
/// <param name="Id">Идентификатор диалога.</param>
/// <param name="Kind">Вид диалога: Direct или Group.</param>
/// <param name="GroupId">Идентификатор группы для группового чата.</param>
/// <param name="CreatedByUserId">Идентификатор пользователя, создавшего диалог.</param>
/// <param name="CreatedAt">Время создания в UTC.</param>
public record ConversationDto(
    int Id,
    string Kind,
    int? GroupId,
    int CreatedByUserId,
    DateTime CreatedAt);