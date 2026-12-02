namespace TutorPupil.Application.DTO
{
    /// <summary>Диалог в списке текущего пользователя.</summary>
    /// <param name="Id">Идентификатор диалога.</param>
    /// <param name="Kind">Вид диалога: Direct или Group.</param>
    /// <param name="GroupId">Идентификатор группы для группового чата; для личного диалога пусто.</param>
    /// <param name="Title">Название для показа: имя собеседника или название группы.</param>
    /// <param name="CreatedAt">Время создания в UTC.</param>
    /// <param name="LastMessage">Последнее сообщение; пусто, если сообщений нет.</param>
    public record ConversationListItemDto(
        int Id,
        string Kind,
        int? GroupId,
        string? Title,
        DateTime CreatedAt,
        MessageDto? LastMessage
    );

    /// <summary>Диалог с участниками.</summary>
    /// <param name="Conversation">Данные диалога.</param>
    /// <param name="Participants">Участники диалога.</param>
    public record ConversationDetailDto(
        ConversationDto Conversation,
        IReadOnlyList<ConversationParticipantDto> Participants
    );
}
