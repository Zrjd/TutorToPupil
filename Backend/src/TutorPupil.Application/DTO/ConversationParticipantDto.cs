namespace TutorPupil.Application.DTO
{
    /// <summary>Участник диалога.</summary>
    /// <param name="ConversationId">Идентификатор диалога.</param>
    /// <param name="UserId">Идентификатор учётной записи участника.</param>
    /// <param name="DisplayName">Отображаемое имя участника.</param>
    /// <param name="JoinedAt">Время добавления участника в UTC.</param>
    public record ConversationParticipantDto(
        int ConversationId,
        int UserId,
        string? DisplayName,
        DateTime JoinedAt
    );
}
