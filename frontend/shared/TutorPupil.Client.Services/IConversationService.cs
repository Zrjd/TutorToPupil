using TutorPupil.Client.Contracts;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Contracts.Requests;

namespace TutorPupil.Client.Services;

public interface IConversationService
{
    Task<ServiceResult<List<ConversationListItemDto>>> GetMineAsync(CancellationToken ct = default);
    Task<ServiceResult<ConversationDetailDto>> GetByIdAsync(int id, CancellationToken ct = default);
    Task<ServiceResult<ConversationDetailDto>> CreateDirectAsync(CreateDirectConversationRequest request, CancellationToken ct = default);
    Task<ServiceResult<ConversationDetailDto>> CreateGroupAsync(CreateGroupConversationRequest request, CancellationToken ct = default);
    Task<ServiceResult<List<MessageDto>>> GetMessagesAsync(int id, int? before = null, int limit = 50, CancellationToken ct = default);
    Task<ServiceResult<MessageDto>> SendMessageAsync(int id, SendMessageRequest request, CancellationToken ct = default);
}