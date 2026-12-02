namespace TutorPupil.Client.Contracts.DTO;

/// <summary>Диалог в списке текущего пользователя.</summary>
/// <param name="Id">Идентификатор диалога.</param>
/// <param name="Kind">Вид диалога: Direct или Group.</param>
/// <param name="GroupId">Идентификатор группы для группового чата.</param>
/// <param name="Title">Название для показа.</param>
/// <param name="CreatedAt">Время создания в UTC.</param>
/// <param name="LastMessage">Последнее сообщение.</param>
public record ConversationListItemDto(
    int Id,
    string Kind,
    int? GroupId,
    string? Title,
    DateTime CreatedAt,
    MessageDto? LastMessage);