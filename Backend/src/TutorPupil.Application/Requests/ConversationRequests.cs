namespace TutorPupil.Application.Requests
{
    /// <summary>Создание личного диалога преподавателя с учеником.</summary>
    /// <param name="PupilId">Идентификатор ученика.</param>
    public record CreateDirectConversationRequest(int PupilId);

    /// <summary>Создание общего чата группы.</summary>
    /// <param name="GroupId">Идентификатор группы преподавателя.</param>
    public record CreateGroupConversationRequest(int GroupId);

    /// <summary>Отправка сообщения в диалог.</summary>
    /// <param name="Body">Текст сообщения.</param>
    public record SendMessageRequest(string Body);
}
