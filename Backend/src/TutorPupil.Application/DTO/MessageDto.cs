namespace TutorPupil.Application.DTO
{
    /// <summary>Сообщение в личном диалоге или групповом чате.</summary>
    /// <param name="Id">Идентификатор сообщения.</param>
    /// <param name="ConversationId">Идентификатор диалога.</param>
    /// <param name="SenderUserId">Идентификатор учётной записи автора.</param>
    /// <param name="Body">Текст сообщения.</param>
    /// <param name="SentAt">Время отправки в UTC.</param>
    public record MessageDto(
        int Id,
        int ConversationId,
        int SenderUserId,
        string Body,
        DateTime SentAt
    );
}
