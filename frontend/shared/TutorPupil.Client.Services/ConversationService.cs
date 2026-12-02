using TutorPupil.Client.Contracts;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Contracts.Requests;

namespace TutorPupil.Client.Services;

public class ConversationService : ApiClient, IConversationService
{
    public ConversationService(HttpClient httpClient, string baseUrl) : base(httpClient, baseUrl) { }

    public Task<ServiceResult<List<ConversationListItemDto>>> GetMineAsync(CancellationToken ct = default) =>
        GetAsync<List<ConversationListItemDto>>("api/conversations", ct);

    public Task<ServiceResult<ConversationDetailDto>> GetByIdAsync(int id, CancellationToken ct = default) =>
        GetAsync<ConversationDetailDto>($"api/conversations/{id}", ct);

    public Task<ServiceResult<ConversationDetailDto>> CreateDirectAsync(CreateDirectConversationRequest request, CancellationToken ct = default) =>
        PostAsync<ConversationDetailDto>("api/conversations/direct", request, ct);

    public Task<ServiceResult<ConversationDetailDto>> CreateGroupAsync(CreateGroupConversationRequest request, CancellationToken ct = default) =>
        PostAsync<ConversationDetailDto>("api/conversations/group", request, ct);

    public Task<ServiceResult<List<MessageDto>>> GetMessagesAsync(int id, int? before = null, int limit = 50, CancellationToken ct = default)
    {
        var qs = new List<string> { $"limit={limit}" };
        if (before.HasValue) qs.Add($"before={before.Value}");
        return GetAsync<List<MessageDto>>($"api/conversations/{id}/messages?{string.Join("&", qs)}", ct);
    }

    public Task<ServiceResult<MessageDto>> SendMessageAsync(int id, SendMessageRequest request, CancellationToken ct = default) =>
        PostAsync<MessageDto>($"api/conversations/{id}/messages", request, ct);
}