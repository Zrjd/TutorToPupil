using TutorPupil.Application.DTO;
using TutorPupil.Application.Requests;

namespace TutorPupil.Application.Services
{
    public interface IConversationService
    {
        /// <summary>
        /// Диалоги текущего пользователя: личные, где он участник, и групповые чаты его групп.
        /// 403 — учётная запись не привязана ни к преподавателю, ни к ученику.
        /// </summary>
        Task<ServiceResult<List<ConversationListItemDto>>> GetMineAsync(int userId);

        /// <summary>
        /// Диалог с участниками; 404 — диалога нет или пользователь не участник.
        /// </summary>
        Task<ServiceResult<ConversationDetailDto>> GetDetailAsync(int userId, int conversationId);

        /// <summary>
        /// Создаёт личный диалог преподавателя с учеником. Только преподаватель.
        /// Если диалог этой пары уже есть, возвращает существующий (200), иначе создаёт (201).
        /// 404 — ученик не найден, 403 — нет привязки к преподавателю.
        /// </summary>
        Task<ServiceResult<ConversationDetailDto>> CreateDirectAsync(
            int userId, CreateDirectConversationRequest request);

        /// <summary>
        /// Создаёт общий чат группы. Только преподаватель-владелец группы.
        /// Если чат группы уже есть, возвращает существующий (200), иначе создаёт (201).
        /// 404 — группы нет или она чужая, 403 — нет привязки к преподавателю.
        /// Состав участников синхронизируется с группой при чтении и отправке:
        /// добавленные ученики получают доступ, удалённые теряют.
        /// </summary>
        Task<ServiceResult<ConversationDetailDto>> CreateGroupAsync(
            int userId, CreateGroupConversationRequest request);

        /// <summary>
        /// Сообщения диалога от старых к новым. `before` — вернуть сообщения старше указанного.
        /// 404 — диалога нет или пользователь не участник.
        /// </summary>
        Task<ServiceResult<List<MessageDto>>> GetMessagesAsync(
            int userId, int conversationId, int? beforeMessageId, int limit);

        /// <summary>
        /// Отправляет сообщение в диалог; 404 — диалога нет или пользователь не участник.
        /// </summary>
        Task<ServiceResult<MessageDto>> SendMessageAsync(
            int userId, int conversationId, SendMessageRequest request);
    }
}
